using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FocusGrid.Interfaces;
using FocusGrid.Models;

namespace FocusGrid.Storage;

public class JsonStorageService : IStorageService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _filePath;

    public JsonStorageService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "focusgrid-data.json");
    }

    public AppData Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return new AppData();
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<AppData>(json, Options) ?? new AppData();
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Не удалось прочитать данные: " + ex.Message);
            try { File.Copy(_filePath, _filePath + ".bak", overwrite: true); } catch { }
            return new AppData();
        }
    }

    public void Save(AppData data)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, Options);
            var tmp = _filePath + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            // Ошибка записи не должна ронять приложение.
            Debug.WriteLine("Не удалось сохранить данные: " + ex.Message);
        }
    }
}