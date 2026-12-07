using OpenCvSharp;
using OpenCvSharp.Dnn;
using CvSize = OpenCvSharp.Size;
using System.Runtime.InteropServices;
using System.Text;

namespace PortariaQuintaDeTambore;

/// <summary>Local face detection and feature comparison for the gate camera.</summary>
internal sealed class FaceScanner : IDisposable
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetShortPathName(string longPath, StringBuilder shortPath, uint bufferLength);

    private readonly FaceDetectorYN detector;
    private readonly Net recognizer;
    private readonly Dictionary<string, float[]> enrolled = new(StringComparer.OrdinalIgnoreCase);

    public FaceScanner(string detectorPath, string recognizerPath)
    {
        // OpenCV's native loader may misread UTF-8 paths on Windows when the Windows
        // account folder contains accents (for example, C:\Users\Usuário).
        detector = FaceDetectorYN.Create(NativePath(detectorPath), "", new CvSize(320, 320), .75f, .3f, 5000);
        recognizer = Net.ReadNetFromONNX(NativePath(recognizerPath)) ?? throw new InvalidOperationException("Não foi possível carregar o modelo facial.");
    }

    private static string NativePath(string path)
    {
        var buffer = new StringBuilder(1024);
        var folder = Path.GetDirectoryName(path);
        var file = Path.GetFileName(path);
        if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(file)) return path;
        var length = GetShortPathName(folder, buffer, (uint)buffer.Capacity);
        // Keep the original .onnx filename: Windows 8.3 aliases truncate its 4-letter extension.
        return length > 0 && length < buffer.Capacity ? Path.Combine(buffer.ToString(), file) : path;
    }

    public bool AddProfile(string key, Mat reference)
    {
        var feature = Feature(reference);
        if (feature is null) return false;
        enrolled[key] = feature;
        return true;
    }

    public (string? Key, Mat Preview, bool HasFace) Scan(Mat frame)
    {
        var preview = frame.Clone();
        using var small = ToSquare(frame);
        using var faces = new Mat();
        detector.Detect(small, faces);
        if (faces.Empty() || faces.Rows == 0) return (null, preview, false);

        var bestKey = (string?)null;
        var bestScore = -1f;
        var faceCount = faces.Rows;
        for (var row = 0; row < faceCount; row++)
        {
            using var face = faces.Row(row);
            var query = FeatureFromDetection(small, face);
            if (query is null) continue;
            foreach (var pair in enrolled)
            {
                var score = Cosine(query, pair.Value);
                if (score > bestScore) { bestScore = score; bestKey = pair.Key; }
            }
        }
        return (bestScore >= .363f ? bestKey : null, preview, true);
    }

    private float[]? Feature(Mat image)
    {
        using var small = ToSquare(image);
        using var faces = new Mat();
        detector.Detect(small, faces);
        if (faces.Empty() || faces.Rows == 0) return null;
        using var face = faces.Row(0);
        return FeatureFromDetection(small, face);
    }

    private static Mat ToSquare(Mat image)
    {
        var scale = Math.Min(320d / image.Width, 320d / image.Height);
        var width = Math.Max(1, (int)Math.Round(image.Width * scale));
        var height = Math.Max(1, (int)Math.Round(image.Height * scale));
        using var resized = new Mat();
        Cv2.Resize(image, resized, new CvSize(width, height));
        var square = new Mat(new CvSize(320, 320), image.Type(), Scalar.Black);
        using var roi = new Mat(square, new Rect((320 - width) / 2, (320 - height) / 2, width, height));
        resized.CopyTo(roi);
        return square;
    }

    private float[]? FeatureFromDetection(Mat image, Mat face)
    {
        try
        {
            // Align all five YuNet landmarks to SFace's 112x112 reference geometry.
            var source = new[]
            {
                new Point2f(face.At<float>(0, 4), face.At<float>(0, 5)),
                new Point2f(face.At<float>(0, 6), face.At<float>(0, 7)),
                new Point2f(face.At<float>(0, 8), face.At<float>(0, 9)),
                new Point2f(face.At<float>(0, 10), face.At<float>(0, 11)),
                new Point2f(face.At<float>(0, 12), face.At<float>(0, 13))
            };
            var target = new[] { new Point2f(38.2946f,51.6963f), new Point2f(73.5318f,51.5014f), new Point2f(56.0252f,71.7366f), new Point2f(41.5493f,92.3655f), new Point2f(70.7299f,92.2041f) };
            var mx=source.Average(p=>(double)p.X);var my=source.Average(p=>(double)p.Y);var tx=target.Average(p=>(double)p.X);var ty=target.Average(p=>(double)p.Y);double aa=0,bb=0,denom=0;
            for(var i=0;i<source.Length;i++){var sx=source[i].X-mx;var sy=source[i].Y-my;var ux=target[i].X-tx;var uy=target[i].Y-ty;aa+=sx*ux+sy*uy;bb+=sx*uy-sy*ux;denom+=sx*sx+sy*sy;}
            if(denom<1e-6)return null;aa/=denom;bb/=denom;
            using var transform = new Mat(2,3,MatType.CV_64FC1,Scalar.All(0));transform.Set(0,0,aa);transform.Set(0,1,-bb);transform.Set(0,2,tx-aa*mx+bb*my);transform.Set(1,0,bb);transform.Set(1,1,aa);transform.Set(1,2,ty-bb*mx-aa*my);
            using var aligned = new Mat();
            Cv2.WarpAffine(image, aligned, transform, new CvSize(112, 112));
            using var blob = CvDnn.BlobFromImage(aligned, 1.0, new CvSize(112, 112), new Scalar(), true, false);
            recognizer.SetInput(blob);
            using var output = recognizer.Forward();
            var values = new float[(int)output.Total()];
            output.GetArray(out values);
            var norm = Math.Sqrt(values.Sum(v => (double)v * v));
            if (norm < 1e-9) return null;
            return values.Select(v => (float)(v / norm)).ToArray();
        }
        catch { return null; }
    }

    private static float Cosine(float[] a, float[] b)
    {
        if (a.Length != b.Length) return -1;
        double sum = 0;
        for (var i = 0; i < a.Length; i++) sum += a[i] * b[i];
        return (float)sum;
    }

    public void Dispose() { detector.Dispose(); recognizer.Dispose(); }
}
