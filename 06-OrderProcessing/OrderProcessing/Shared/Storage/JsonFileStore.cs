using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using OrderProcessing.Shared.Exceptions;

namespace OrderProcessing.Shared.Storage;

public sealed class JsonFileStore
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
      WriteIndented = true,
      PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
      Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    private readonly ConcurrentDictionary<string, SemaphoreSlim> _fileLocks = new();

    private SemaphoreSlim GetFileLock(string filePath)
    {
        return _fileLocks.GetOrAdd(filePath, _ => new SemaphoreSlim(1, 1));
    }

    public async Task WriteAsync<T>(string fileName, IEnumerable<T> values, CancellationToken ct = default)
    {
        string path = Path.Combine(DataFiles.DataDirectory, fileName);

        SemaphoreSlim fileLock = GetFileLock(path);

        await fileLock.WaitAsync(ct);

        string tempFilePath = $"{path}.{Guid.NewGuid():N}.tmp";
        
        try
        {
            var serializer = JsonSerializer.Serialize<IEnumerable<T>>(values, _jsonOptions);

            await using(StreamWriter writer = new StreamWriter(tempFilePath, 
                append: false, 
                encoding: Encoding.UTF8))
            {
                await writer.WriteAsync(serializer.AsMemory(), ct);

                await writer.FlushAsync(ct);
            }
                
            File.Move(tempFilePath, path, overwrite: true);
        }
        finally
        {
            if(File.Exists(tempFilePath))
            {
                File.Delete(tempFilePath);
            }

            fileLock.Release();
        }
    }

    public async Task<IEnumerable<T>> ReadAsync<T>(string fileName, CancellationToken ct = default)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);

        if(!File.Exists(filePath))
            return Enumerable.Empty<T>();

        SemaphoreSlim fileLock = GetFileLock(filePath);

        await fileLock.WaitAsync(ct);

        try
        {  
            IEnumerable<T>? values; 
            using(StreamReader reader = new StreamReader(filePath, Encoding.UTF8))
            {
                
                string? json = await reader.ReadToEndAsync(ct);
                
                values = JsonSerializer.Deserialize<List<T>>(json, _jsonOptions) 
                    ?? Enumerable.Empty<T>();
            }

            return values;
        }
        catch(JsonException ex)
        {
            throw new DataFileCorruptedException(fileName, 
                $"File '{fileName}' contains invalid JSON. {ex.Message}");
        }
        finally
        {
            fileLock.Release();
        }
    }

    public void Write<T>(string fileName, IEnumerable<T> values)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);

        SemaphoreSlim fileLock = GetFileLock(filePath);

        fileLock.Wait(); 

        string tempFilePath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            var json = JsonSerializer.Serialize<IEnumerable<T>>(values, _jsonOptions);

            using(StreamWriter writer = new StreamWriter(tempFilePath, 
                                                        append: false, 
                                                        encoding: Encoding.UTF8))
            {

                writer.Write(json);

                writer.Flush();
            }

            File.Move(tempFilePath, filePath, overwrite: true);
        }
        finally
        {
            if(File.Exists(tempFilePath))
                File.Delete(tempFilePath);

            fileLock.Release();
        }
    }

    public async Task WriteSingelAsync<T>(string fileName, T value, CancellationToken ct = default)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);

        SemaphoreSlim fileLock =  GetFileLock(filePath);

        await fileLock.WaitAsync(ct);

        string tempFilePath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            var serializer = JsonSerializer.Serialize<T>(value, _jsonOptions);

            await File.WriteAllTextAsync(tempFilePath, serializer, ct);

            File.Move(tempFilePath, filePath, overwrite: true);
        }
        finally
        {
            if(File.Exists(tempFilePath))
                File.Delete(tempFilePath);

            fileLock.Release();
        }
    }

    public IEnumerable<T> Read<T>(string fileName)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);

        SemaphoreSlim fileLock = GetFileLock(filePath);

        fileLock.Wait(); 
        
        if(!File.Exists(filePath))
            return Enumerable.Empty<T>();

        try
        {
            using(StreamReader reader = new StreamReader(filePath, encoding: Encoding.UTF8))
            {
                var json = reader.ReadToEnd();

                IEnumerable<T> values = JsonSerializer.Deserialize<IEnumerable<T>>(json, _jsonOptions) 
                    ?? Enumerable.Empty<T>();

                return values;
            }
        }
        catch(JsonException ex)
        {
            throw new DataFileCorruptedException(fileName, 
                $"File '{fileName}' contains invalid JSON. {ex.Message}");
        }
        finally
        {
            fileLock.Release();
        }
    } 

    public async Task UnsafeWriteAsync<T>(string fileName, IEnumerable<T> values, CancellationToken ct = default)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);

        string tempFilePath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        string json = JsonSerializer.Serialize<IEnumerable<T>>(values, _jsonOptions);

        await using(StreamWriter writer = new StreamWriter(tempFilePath, false, Encoding.UTF8))
        {
            
            await writer.WriteAsync(json.AsMemory(), ct);

            await writer.FlushAsync(ct);
        }

        File.Move(tempFilePath, filePath, overwrite: true);

        if(File.Exists(tempFilePath))
        {
            File.Delete(tempFilePath);
        }
    }

    public async Task<IEnumerable<T>> UnsafeReadAsync<T>(string fileName, CancellationToken ct = default)
    {
        string filePath = Path.Combine(DataFiles.DataDirectory, fileName);
        
        if(!File.Exists(filePath))
            return Enumerable.Empty<T>();
            
        try
        {  
            IEnumerable<T>? values; 
            using(StreamReader reader = new StreamReader(filePath, Encoding.UTF8))
            {
                
                string? json = await reader.ReadToEndAsync(ct);
                
                values = JsonSerializer.Deserialize<List<T>>(json, _jsonOptions) 
                    ?? Enumerable.Empty<T>();
            }

            return values;
        }
        catch(JsonException ex)
        {
            throw new DataFileCorruptedException(fileName, 
                $"File '{fileName}' contains invalid JSON. {ex.Message}");
        }
    }
}