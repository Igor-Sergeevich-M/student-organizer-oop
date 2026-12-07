using FocusGrid.Models;

namespace FocusGrid.Interfaces;

public interface IStorageService
{
    AppData Load();
    void Save(AppData data);
}