using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

public class Mp4GifSplitter
{
    public string InputVideo { get; }
    public string OutputDirectory { get; }
    public int NumberOfSegments { get; }
    public int GifWidth { get; }
    public int Fps { get; }
    public bool Verbose { get; set; } = false;

    public Mp4GifSplitter(
        string inputVideo,
        string outputDirectory,
        int numberOfSegments = 9,
        int gifWidth = 800,
        int fps = 10)
    {
        InputVideo = inputVideo;
        OutputDirectory = outputDirectory;
        NumberOfSegments = numberOfSegments;
        GifWidth = gifWidth;
        Fps = fps;
    }

    public void Run()
    {
        if (!File.Exists(InputVideo))
            throw new FileNotFoundException("Input video not found", InputVideo);

        Directory.CreateDirectory(OutputDirectory);

        Console.WriteLine("\n=== MP4 → GIF SPLITTER ===");

        double totalSeconds = GetVideoDurationSeconds(InputVideo);
        long totalMs = (long)(totalSeconds * 1000);

        Console.WriteLine($"Video duration: {totalMs} ms ({totalSeconds:F2} s)");

        long segmentMs = totalMs / NumberOfSegments;

        Console.WriteLine($"Splitting into {NumberOfSegments} segments of ~{segmentMs} ms\n");

        for (int i = 0; i < NumberOfSegments; i++)
        {
            long startMs = i * segmentMs;
            long endMs = (i == NumberOfSegments - 1) ? totalMs : (i + 1) * segmentMs;
            long durationMs = endMs - startMs;

            string outputFile = Path.Combine(
                OutputDirectory,
                $"slide_{(i + 1).ToString("000")}_{startMs}_to_{endMs}.gif"
            );

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Segment {i + 1}/{NumberOfSegments}: {startMs} → {endMs} ms");
            Console.ResetColor();

            string arguments =
                $"-y -ss {startMs}ms -i \"{InputVideo}\" -t {durationMs}ms " +
                $"-vf \"fps={Fps},scale={GifWidth}:-1:flags=lanczos," +
                $"split[s0][s1];[s0]palettegen[p];[s1][p]paletteuse\" -loop 0 " +
                $"\"{outputFile}\"";

            RunFFmpeg(arguments);

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"Created {Path.GetFileName(outputFile)}\n");
            Console.ResetColor();
        }

        Console.WriteLine("\nDONE — all GIFs created.\n");
    }


    // -------------------------
    // Helper: Get MP4 duration
    // -------------------------
    private double GetVideoDurationSeconds(string file)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "ffprobe",
            Arguments = $"-v error -show_entries format=duration " +
                        "-of default=noprint_wrappers=1:nokey=1 " +
                        $"\"{file}\"",
            RedirectStandardOutput = true,
            UseShellExecute = false
        };

        Process p = Process.Start(psi);
        string output = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();

        return double.Parse(output, CultureInfo.InvariantCulture);
    }


    // -------------------------
    // Helper: Execute ffmpeg
    // -------------------------
    private void RunFFmpeg(string arguments)
    {
        arguments = "-y " + arguments;

        var psi = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        };

        using (var p = new Process())
        {
            p.StartInfo = psi;

            if (Verbose)
            {
                // Show ffmpeg output
                p.ErrorDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        Console.WriteLine(e.Data);
                };
                p.OutputDataReceived += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        Console.WriteLine(e.Data);
                };
            }
            else
            {
                // Drain silently to avoid deadlocks
                p.ErrorDataReceived += (s, e) => { /* ignore */ };
                p.OutputDataReceived += (s, e) => { /* ignore */ };
            }

            p.Start();
            p.BeginErrorReadLine();
            p.BeginOutputReadLine();
            p.WaitForExit();

            if (p.ExitCode != 0)
                throw new Exception($"FFmpeg exited with code {p.ExitCode}");
        }
    }


}
