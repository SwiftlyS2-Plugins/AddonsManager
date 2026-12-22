using System.Globalization;
using SwiftlyS2.Shared;
using SwiftlyS2.Shared.FileSystem;
using SwiftlyS2.Shared.SteamAPI;

namespace AddonsManager.Utils;

public class AddonsUtilities
{
    private ISwiftlyCore Core;
    private string CurrentWorkshopMap = string.Empty;
    // null = no pending map load; empty = explicit switch to non-addon map; non-empty = workshop/official addon ID.
    private string? LoadingWorkshopMap;
    private List<string> MountedAddons = [];
    private List<PublishedFileId_t> ImportantDownloads = [];
    private Queue<PublishedFileId_t> DownloadQueue = [];

    public AddonsUtilities(ISwiftlyCore core)
    {
        Core = core;
        core.Registrator.Register(this);
    }

    public static bool TryNormalizeWorkshopId(string? raw, out string normalized)
    {
        normalized = string.Empty;
        var value = raw?.Trim();

        if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) || id == 0)
            return false;

        normalized = id.ToString(CultureInfo.InvariantCulture);
        return true;
    }

    public List<string> StringToVector(string input)
    {
        if (string.IsNullOrEmpty(input)) return [];
        return input.Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
    }

    public string VectorToString(List<string> vector)
    {
        return string.Join(",", vector);
    }

    public string BuildAddonPath(string addonName, bool legacy = false)
    {
        return $"{Core.GameFileSystem.GetSearchPath("EXECUTABLE_PATH", GetSearchPathTypes_t.GET_SEARCH_PATH_ALL, 1)}steamapps/workshop/content/730/{addonName}/{addonName}{(legacy ? "" : "_dir")}.vpk";
    }

    public string GetCurrentWorkshopMap()
    {
        return CurrentWorkshopMap;
    }

    public void SetCurrentWorkshopMap(string mapName)
    {
        CurrentWorkshopMap = mapName;
    }

    public void ClearCurrentWorkshopMap()
    {
        SetCurrentWorkshopMap(string.Empty);
    }

    public string? GetLoadingWorkshopMap()
    {
        return LoadingWorkshopMap;
    }

    public void SetLoadingWorkshopMap(string mapName)
    {
        LoadingWorkshopMap = mapName;
    }

    public bool TryCommitLoadingWorkshopMap(out string committedMap)
    {
        if (LoadingWorkshopMap is null)
        {
            committedMap = CurrentWorkshopMap;
            return false;
        }

        CurrentWorkshopMap = LoadingWorkshopMap;
        LoadingWorkshopMap = null;
        committedMap = CurrentWorkshopMap;
        return true;
    }

    public List<string> GetMountedAddons()
    {
        return MountedAddons;
    }

    public Queue<PublishedFileId_t> GetDownloadQueue()
    {
        return DownloadQueue;
    }

    public List<PublishedFileId_t> GetImportantDownloads()
    {
        return ImportantDownloads;
    }

    // Callbacks can arrive out of order, so the finished addon isn't always the one waiting first
    public bool RemoveFromDownloadQueue(PublishedFileId_t addonId)
    {
        if (!DownloadQueue.Contains(addonId)) return false;

        var remaining = DownloadQueue.Where(id => id != addonId).ToList();
        DownloadQueue.Clear();
        foreach (var id in remaining) DownloadQueue.Enqueue(id);

        return true;
    }
}