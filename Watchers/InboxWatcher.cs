using OrderFlow.Console.Models;
using OrderFlow.Console.Persistence;
using OrderFlow.Console.Services;

namespace OrderFlow.Console.Watchers;

public class InboxWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly OrderPipeline _pipeline;
    private readonly OrderRepository _repo;
    private readonly string _inboxPath;
    private readonly SemaphoreSlim _semaphore = new(2); // max 2 pliki naraz

    public InboxWatcher(string path, OrderPipeline pipeline)
    {
        _inboxPath = path;
        _pipeline = pipeline;
        _repo = new OrderRepository();

        Directory.CreateDirectory(_inboxPath);
        Directory.CreateDirectory(Path.Combine(_inboxPath, "processed"));
        Directory.CreateDirectory(Path.Combine(_inboxPath, "failed"));

        _watcher = new FileSystemWatcher(_inboxPath, "*.json")
        {
            EnableRaisingEvents = true
        };
        
        _watcher.Created += OnFileCreated;
    }

    private void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        // puszczamy w tle zeby nie przyblokowac glownego watku
        Task.Run(async () => await ProcessFileSafelyAsync(e.FullPath));
    }

    private async Task ProcessFileSafelyAsync(string filePath)
    {
        await _semaphore.WaitAsync();
        try
        {
            await Task.Delay(500); // czekamy az plik zrzuci sie na dysk do konca

            System.Console.WriteLine($"[watcher] nowy plik zlapany: {Path.GetFileName(filePath)}");
            
            var orders = await _repo.LoadFromJsonAsync(filePath);
            
            foreach (var order in orders)
            {
                await _pipeline.ProcessOrderAsync(order);
            }

            // przerzucamy do zrobionych
            string dest = Path.Combine(_inboxPath, "processed", Path.GetFileName(filePath));
            if (File.Exists(dest)) File.Delete(dest);
            File.Move(filePath, dest);
            
            System.Console.WriteLine($"[watcher] plik zrobiony i przesuniety do processed.");
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"[watcher] blad: {ex.Message}");
            
            string dest = Path.Combine(_inboxPath, "failed", Path.GetFileName(filePath));
            if (File.Exists(dest)) File.Delete(dest);
            File.Move(filePath, dest);
            await File.WriteAllTextAsync($"{dest}.error.txt", "blad podczas ladowania jsona: " + ex.Message);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public void Dispose()
    {
        _watcher.EnableRaisingEvents = false;
        _watcher.Dispose();
        _semaphore.Dispose();
    }
}