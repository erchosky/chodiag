using ChoskyDiag.Logging;

namespace Chodiag.Tests;

public sealed class SimpleLoggerTests
{
    [Fact]
    public void SimpleLogger_writes_concurrent_lines_without_corrupting_file()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChodiagLoggerTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var logger = new SimpleLogger(root);

            Parallel.For(0, 120, i => logger.Info($"message-{i}"));

            var lines = File.ReadAllLines(logger.LogPath);
            Assert.Equal(120, lines.Length);
            Assert.All(lines, line =>
            {
                Assert.Contains(" [INFO] message-", line);
                Assert.True(DateTimeOffset.TryParse(line[..33], out _));
            });
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
