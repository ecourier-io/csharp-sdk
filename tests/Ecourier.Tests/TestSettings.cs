// The test classes are internal, as everything in this project is.
[assembly: DiscoverInternals]

// Some tests measure time and others run the dotnet tool on this repository, so no two run at once.
[assembly: DoNotParallelize]
