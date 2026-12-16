using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ShieldNet;

public sealed class BackgroundEngine : IDisposable
{
    private readonly Control host;
    private readonly object frameLock = new();
    private Bitmap currentFrame;
    private Image gifImage;
    private bool isGif;
    private Thread videoThread;
    private volatile bool stopVideo;
    private readonly System.Windows.Forms.Timer redrawTimer;
    private int targetW = 840;
    private int targetH = 548;

    public string CurrentPath { get; private set; } = "";
    public bool HasMedia => !string.IsNullOrEmpty(CurrentPath) && (currentFrame != null || isGif || videoThread != null);

    public BackgroundEngine(Control hostControl)
    {
        host = hostControl;
        redrawTimer = new System.Windows.Forms.Timer { Interval = 33 };
        redrawTimer.Tick += (_, _) =>
        {
            if (host.IsDisposed || !host.Visible) return;
            if (isGif && gifImage != null)
            {
                ImageAnimator.UpdateFrames(gifImage);
                host.Invalidate(false);
            }
            else if (videoThread != null)
            {
                host.Invalidate(false);
            }
        };
    }

    public void SetTargetSize(int w, int h)
    {
        if (w > 0 && h > 0)
        {
            targetW = w;
            targetH = h;
        }
    }

    public void Clear()
    {
        stopVideo = true;
        redrawTimer.Stop();
        var vt = videoThread;
        videoThread = null;
        if (vt != null && vt.IsAlive)
        {
            try { vt.Join(300); } catch { }
        }

        lock (frameLock)
        {
            currentFrame?.Dispose();
            currentFrame = null;
        }
        if (gifImage != null)
        {
            try { ImageAnimator.StopAnimate(gifImage, null); } catch { }
            gifImage.Dispose();
            gifImage = null;
        }
        isGif = false;
        CurrentPath = "";
        host.Invalidate(true);
    }

    public bool Load(string path, out string error)
    {
        error = "";
        Clear();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            error = "Файл не найден.";
            return false;
        }

        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".gif")
        {
            try
            {
                gifImage = Image.FromFile(path);
                if (ImageAnimator.CanAnimate(gifImage))
                {
                    isGif = true;
                    ImageAnimator.Animate(gifImage, (_, _) => { });
                    CurrentPath = path;
                    redrawTimer.Start();
                    host.Invalidate(true);
                    return true;
                }
                gifImage.Dispose();
                gifImage = null;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        if (ext is ".png" or ".jpg" or ".jpeg" or ".bmp" or ".webp" or ".gif")
        {
            try
            {
                using var raw = Image.FromFile(path);
                var fitted = RenderCover(raw, targetW, targetH);
                lock (frameLock) currentFrame = fitted;
                CurrentPath = path;
                host.Invalidate(true);
                return true;
            }
            catch (Exception ex)
            {
                error = "Не удалось открыть изображение: " + ex.Message;
                return false;
            }
        }

        // Видео (.mp4, .mov, .wmv, .avi, .mkv) через Windows Media Foundation
        try
        {
            CurrentPath = path;
            stopVideo = false;
            videoThread = new Thread(() => VideoLoop(path)) { IsBackground = true };
            videoThread.SetApartmentState(ApartmentState.MTA);
            videoThread.Start();
            redrawTimer.Start();
            host.Invalidate(true);
            return true;
        }
        catch (Exception ex)
        {
            CurrentPath = "";
            error = "Не удалось запустить видео: " + ex.Message;
            return false;
        }
    }

    public void PaintBackground(Graphics g, Rectangle bounds, int dimAlpha)
    {
        if (isGif && gifImage != null)
        {
            DrawImageCover(g, gifImage, bounds);
        }
        else
        {
            lock (frameLock)
            {
                if (currentFrame != null)
                    g.DrawImageUnscaled(currentFrame, 0, 0);
            }
        }

        if (dimAlpha > 0)
        {
            Color tint = UiTheme.IsDark ? Color.FromArgb(dimAlpha, 10, 12, 18) : Color.FromArgb(dimAlpha, 240, 244, 250);
            using var br = new SolidBrush(tint);
            g.FillRectangle(br, bounds);
        }
    }

    private static Bitmap RenderCover(Image src, int tw, int th)
    {
        var bmp = new Bitmap(tw, th, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        DrawImageCover(g, src, new Rectangle(0, 0, tw, th));
        return bmp;
    }

    private static void DrawImageCover(Graphics g, Image img, Rectangle dest)
    {
        float rw = (float)dest.Width / img.Width;
        float rh = (float)dest.Height / img.Height;
        float scale = Math.Max(rw, rh);
        float w = img.Width * scale;
        float h = img.Height * scale;
        float x = dest.X + (dest.Width - w) * 0.5f;
        float y = dest.Y + (dest.Height - h) * 0.5f;
        g.DrawImage(img, x, y, w, h);
    }

    // --- WINDOWS MEDIA FOUNDATION VIDEO DECODER ---
    private void VideoLoop(string path)
    {
        bool mfStarted = MFStartup(0x00020070, 0) == 0;
        IntPtr attrs = IntPtr.Zero;
        IntPtr readerPtr = IntPtr.Zero;
        IMFSourceReader reader = null;

        try
        {
            MFCreateAttributes(out attrs, 1);
            if (attrs != IntPtr.Zero)
            {
                var attObj = (IMFAttributes)Marshal.GetObjectForIUnknown(attrs);
                attObj.SetUINT32(MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING, 1);
                Marshal.ReleaseComObject(attObj);
            }

            int hr = MFCreateSourceReaderFromURL(path, attrs, out readerPtr);
            if (hr != 0 || readerPtr == IntPtr.Zero) return;
            reader = (IMFSourceReader)Marshal.GetObjectForIUnknown(readerPtr);

            // Настраиваем выходной формат RGB32 (BGRA)
            MFCreateMediaType(out IntPtr mtPtr);
            var mt = (IMFMediaType)Marshal.GetObjectForIUnknown(mtPtr);
            mt.SetGUID(MF_MT_MAJOR_TYPE, MFMediaType_Video);
            mt.SetGUID(MF_MT_SUBTYPE, MFVideoFormat_RGB32);
            reader.SetCurrentMediaType(MF_SOURCE_READER_FIRST_VIDEO_STREAM, IntPtr.Zero, mtPtr);
            Marshal.ReleaseComObject(mt);
            Marshal.Release(mtPtr);

            // Читаем реальные размеры видеокадра
            reader.GetCurrentMediaType(MF_SOURCE_READER_FIRST_VIDEO_STREAM, out IntPtr curMtPtr);
            var curMt = (IMFMediaType)Marshal.GetObjectForIUnknown(curMtPtr);
            curMt.GetUINT64(MF_MT_FRAME_SIZE, out ulong frameSize);
            int vw = (int)(frameSize >> 32);
            int vh = (int)(frameSize & 0xFFFFFFFF);
            Marshal.ReleaseComObject(curMt);
            Marshal.Release(curMtPtr);

            if (vw <= 0 || vh <= 0) return;

            while (!stopVideo)
            {
                hr = reader.ReadSample(MF_SOURCE_READER_FIRST_VIDEO_STREAM, 0, out _, out int flags, out _, out IntPtr samplePtr);
                if (hr != 0) break;

                if ((flags & MF_SOURCE_READERF_ENDOFSTREAM) != 0)
                {
                    if (samplePtr != IntPtr.Zero) Marshal.Release(samplePtr);
                    // Зацикливаем видео с начала
                    var pos = PropVariantZero();
                    reader.SetCurrentPosition(Guid.Empty, ref pos);
                    continue;
                }

                if (samplePtr == IntPtr.Zero)
                {
                    Thread.Sleep(10);
                    continue;
                }

                try
                {
                    var sample = (IMFSample)Marshal.GetObjectForIUnknown(samplePtr);
                    sample.ConvertToContiguousBuffer(out IntPtr bufPtr);
                    var buf = (IMFMediaBuffer)Marshal.GetObjectForIUnknown(bufPtr);
                    buf.Lock(out IntPtr dataPtr, out _, out int curLen);
                    try
                    {
                        if (curLen >= vw * vh * 4)
                        {
                            using var raw = new Bitmap(vw, vh, vw * 4, PixelFormat.Format32bppRgb, dataPtr);
                            var scaled = RenderCover(raw, targetW, targetH);
                            lock (frameLock)
                            {
                                currentFrame?.Dispose();
                                currentFrame = scaled;
                            }
                        }
                    }
                    finally
                    {
                        buf.Unlock();
                        Marshal.ReleaseComObject(buf);
                        Marshal.Release(bufPtr);
                        Marshal.ReleaseComObject(sample);
                    }
                }
                finally
                {
                    Marshal.Release(samplePtr);
                }

                Thread.Sleep(33); // ~30 FPS плавное воспроизведение
            }
        }
        catch { }
        finally
        {
            if (reader != null) Marshal.ReleaseComObject(reader);
            if (readerPtr != IntPtr.Zero) Marshal.Release(readerPtr);
            if (attrs != IntPtr.Zero) Marshal.Release(attrs);
            if (mfStarted) MFShutdown();
        }
    }

    public void Dispose()
    {
        Clear();
        redrawTimer.Dispose();
    }

    // --- Media Foundation COM Interop ---
    private const int MF_SOURCE_READER_FIRST_VIDEO_STREAM = unchecked((int)0xFFFFFFFC);
    private const int MF_SOURCE_READERF_ENDOFSTREAM = 0x00000002;
    private static readonly Guid MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING = new("FB394F3D-CCF1-42EE-BBB3-F9B845D56D12");
    private static readonly Guid MF_MT_MAJOR_TYPE = new("48EBA18E-F8C9-4687-BF11-0A74C9F96A8F");
    private static readonly Guid MF_MT_SUBTYPE = new("F7E34C9A-42E8-4714-B74B-CB29D72C35E5");
    private static readonly Guid MF_MT_FRAME_SIZE = new("1652C33D-D6B2-4012-B834-72030849A37D");
    private static readonly Guid MFMediaType_Video = new("73646976-0000-0010-8000-00AA00389B71");
    private static readonly Guid MFVideoFormat_RGB32 = new("00000016-0000-0010-8000-00AA00389B71");

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPVARIANT
    {
        public ushort vt;
        public ushort wReserved1, wReserved2, wReserved3;
        public long hVal;
    }

    private static PROPVARIANT PropVariantZero() => new() { vt = 20, hVal = 0 }; // VT_I8 = 20

    [DllImport("mfplat.dll")] private static extern int MFStartup(int version, int dwFlags);
    [DllImport("mfplat.dll")] private static extern int MFShutdown();
    [DllImport("mfplat.dll")] private static extern int MFCreateAttributes(out IntPtr ppMFAttributes, int cInitialSize);
    [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr ppMFType);
    [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)]
    private static extern int MFCreateSourceReaderFromURL(string pwszURL, IntPtr pAttributes, out IntPtr ppSourceReader);

    [ComImport, Guid("2CD2D921-C447-44A7-A13C-4ADABFC247E3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFAttributes
    {
        void _v0(); void _v1(); void _v2(); void _v3(); void _v4(); void _v5(); void _v6(); void _v7(); void _v8(); void _v9();
        void _v10(); void _v11(); void _v12(); void _v13(); void _v14(); void _v15(); void _v16();
        [PreserveSig] int SetUINT32(ref Guid guidKey, int unValue);
    }

    [ComImport, Guid("44AE0FA8-EA31-4109-8D2E-4CAE4997C555"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFMediaType
    {
        void _v0(); void _v1(); void _v2(); void _v3(); void _v4();
        [PreserveSig] int GetUINT64(ref Guid guidKey, out ulong punValue);
        void _v6(); void _v7(); void _v8(); void _v9(); void _v10(); void _v11(); void _v12(); void _v13(); void _v14(); void _v15(); void _v16();
        void _v17(); void _v18(); void _v19(); void _v20();
        [PreserveSig] int SetGUID(ref Guid guidKey, ref Guid guidValue);
    }

    [ComImport, Guid("70AE66F2-C809-4E4F-8915-BDCB406B7993"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFSourceReader
    {
        void _v0(); void _v1();
        [PreserveSig] int GetCurrentMediaType(int dwStreamIndex, out IntPtr ppMediaType);
        void _v3();
        [PreserveSig] int SetCurrentMediaType(int dwStreamIndex, IntPtr pdwReserved, IntPtr pMediaType);
        [PreserveSig] int SetCurrentPosition(ref Guid guidTimeFormat, ref PROPVARIANT varPosition);
        [PreserveSig] int ReadSample(int dwStreamIndex, int dwControlFlags, out int pdwActualStreamIndex, out int pdwStreamFlags, out long pllTimestamp, out IntPtr ppSample);
    }

    [ComImport, Guid("C40A00F2-B93A-4D80-AE8C-5A1C634F58E4"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFSample
    {
        void _v0(); void _v1(); void _v2(); void _v3(); void _v4(); void _v5(); void _v6(); void _v7(); void _v8(); void _v9();
        void _v10(); void _v11(); void _v12(); void _v13(); void _v14(); void _v15(); void _v16(); void _v17(); void _v18(); void _v19();
        void _v20(); void _v21(); void _v22(); void _v23(); void _v24(); void _v25(); void _v26(); void _v27(); void _v28(); void _v29();
        void _v30(); void _v31(); void _v32(); void _v33(); void _v34(); void _v35();
        [PreserveSig] int ConvertToContiguousBuffer(out IntPtr ppBuffer);
    }

    [ComImport, Guid("045FA593-8799-42B8-BC8D-8968C6453507"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMFMediaBuffer
    {
        [PreserveSig] int Lock(out IntPtr ppbBuffer, out int pcbMaxLength, out int pcbCurrentLength);
        [PreserveSig] int Unlock();
    }
}
