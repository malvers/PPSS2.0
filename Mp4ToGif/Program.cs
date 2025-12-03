class Program
{
    static void Main()
    {
        var splitter = new Mp4GifSplitter(
            inputVideo: @"C:\Users\micha\Desktop\PowerPointSlideServer\Slides\PhysikKernenergie.mp4",
            outputDirectory: @"C:\Users\micha\Desktop\PowerPointSlideServer\Slides\GIFs",
            numberOfSegments: 9,
            gifWidth: 800,
            fps: 10
        );

        splitter.Verbose = true;   // ⭐ turn on verbose mode
        splitter.Run();
    }
}
