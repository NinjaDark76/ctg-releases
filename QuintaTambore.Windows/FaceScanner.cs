using OpenCvSharp;
using OpenCvSharp.Dnn;
using CvSize = OpenCvSharp.Size;

namespace PortariaQuintaDeTambore;

/// <summary>Local face detection and feature comparison for the gate camera.</summary>
internal sealed class FaceScanner : IDisposable
{
    private readonly FaceDetectorYN detector;
    private readonly Net recognizer;
    private readonly Dictionary<string, float[]> enrolled = new(StringComparer.OrdinalIgnoreCase);

    public FaceScanner(string detectorPath, string recognizerPath)
    {
        detector = FaceDetectorYN.Create(detectorPath, "", new CvSize(320, 320), .75f, .3f, 5000);
        recognizer = Net.ReadNetFromONNX(recognizerPath) ?? throw new InvalidOperationException("Não foi possível carregar o modelo facial.");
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
        using var small = new Mat();
        Cv2.Resize(frame, small, new CvSize(320, 320));
        using var faces = new Mat();
        detector.Detect(small, faces);
        if (faces.Empty() || faces.Rows == 0) return (null, preview, false);

        var bestKey = (string?)null;
        var bestScore = -1f;
        var faceCount = faces.Rows;
        for (var row = 0; row < faceCount; row++)
        {
            using var face = faces.Row(row);
            var x = (int)(face.At<float>(0, 0) * frame.Width / 320f);
            var y = (int)(face.At<float>(0, 1) * frame.Height / 320f);
            var w = (int)(face.At<float>(0, 2) * frame.Width / 320f);
            var h = (int)(face.At<float>(0, 3) * frame.Height / 320f);
            Cv2.Rectangle(preview, new Rect(Math.Clamp(x, 0, frame.Width - 1), Math.Clamp(y, 0, frame.Height - 1), Math.Clamp(w, 1, frame.Width - Math.Clamp(x, 0, frame.Width - 1)), Math.Clamp(h, 1, frame.Height - Math.Clamp(y, 0, frame.Height - 1))), Scalar.LimeGreen, 2);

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
        using var small = new Mat();
        Cv2.Resize(image, small, new CvSize(320, 320));
        using var faces = new Mat();
        detector.Detect(small, faces);
        if (faces.Empty() || faces.Rows == 0) return null;
        using var face = faces.Row(0);
        return FeatureFromDetection(small, face);
    }

    private float[]? FeatureFromDetection(Mat image, Mat face)
    {
        try
        {
            // Align using the two eye landmarks and nose from YuNet before SFace.
            var source = new[]
            {
                new Point2f(face.At<float>(0, 4), face.At<float>(0, 5)),
                new Point2f(face.At<float>(0, 6), face.At<float>(0, 7)),
                new Point2f(face.At<float>(0, 8), face.At<float>(0, 9))
            };
            var target = new[] { new Point2f(38.3f, 51.7f), new Point2f(73.5f, 51.5f), new Point2f(56f, 71.7f) };
            using var transform = Cv2.GetAffineTransform(source, target);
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
