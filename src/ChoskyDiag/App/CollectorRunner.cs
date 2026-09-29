using System.Diagnostics;
using ChoskyDiag.Logging;

namespace ChoskyDiag.App;

/// <summary>
/// Ejecuta collectors con timeout y fallback. Un collector lento, colgado o roto
/// nunca bloquea el diagnóstico: se registra en el log y se usa su fallback.
/// </summary>
internal static class CollectorRunner
{
    public static async Task<T> RunAsync<T>(
        string name,
        Func<CancellationToken, Task<T>> collect,
        TimeSpan timeout,
        T fallback,
        SimpleLogger logger,
        CancellationToken parentToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(parentToken);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            // Task.Run es imprescindible: varios collectors hacen trabajo síncrono (WMI,
            // EventLogReader, recorrer carpetas) antes de su primer await. Sin él, ese
            // trabajo bloquearía al llamante, el timeout no llegaría a aplicarse y los
            // collectors no correrían en paralelo.
            var result = await Task.Run(() => collect(linked.Token), linked.Token).WaitAsync(timeout, parentToken);
            logger.Info($"COLLECTOR_OK name={name};ms={stopwatch.ElapsedMilliseconds}");
            return result;
        }
        catch (TimeoutException ex)
        {
            linked.Cancel();
            logger.Warn($"{name} timed out after {timeout.TotalSeconds:0}s.", ex);
            return fallback;
        }
        catch (OperationCanceledException)
        {
            logger.Warn($"{name} canceled after {stopwatch.ElapsedMilliseconds}ms.");
            return fallback;
        }
        catch (Exception ex)
        {
            logger.Warn($"{name} failed.", ex);
            return fallback;
        }
    }

    public static Task<T> Run<T>(
        string name,
        Func<T> collect,
        TimeSpan timeout,
        T fallback,
        SimpleLogger logger,
        CancellationToken parentToken)
    {
        return RunAsync(name, _ => Task.FromResult(collect()), timeout, fallback, logger, parentToken);
    }
}
