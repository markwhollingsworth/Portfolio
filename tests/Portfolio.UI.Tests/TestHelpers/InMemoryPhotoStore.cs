using Portfolio.UI.Models;
using Portfolio.UI.Services.Photos;

namespace Portfolio.UI.Tests.TestHelpers;

/// <summary>
/// An <see cref="IPhotoStore"/> in memory, with the same version checks as blob storage, and hooks to make a
/// test's storage fail or to have "someone else" save the catalog just before the code under test does.
/// </summary>
public sealed class InMemoryPhotoStore : IPhotoStore
{
    public const string BaseUrl = "https://photos.example.test/photography/";

    private int _version;
    private Action? _beforeNextSave;

    public List<PhotoModel> Photos { get; private set; } = [];

    /// <summary>Whether the catalog has been saved, as opposed to never having existed.</summary>
    public bool CatalogExists { get; private set; }

    public Dictionary<string, byte[]> Images { get; } = new();

    public List<string> DeletedImages { get; } = [];

    public int CatalogSaves { get; private set; }

    public int CatalogLoads { get; private set; }

    public Exception? LoadFailure { get; set; }

    public Exception? SaveFailure { get; set; }

    /// <summary>Image names whose save throws.</summary>
    public Func<string, bool> FailImage { get; set; } = _ => false;

    public void Seed(params PhotoModel[] photos)
    {
        Photos = [.. photos];
        CatalogExists = true;
        _version++;
    }

    /// <summary>Makes another writer change the catalog after the next load and before the next save.</summary>
    public void SomeoneElseSavesFirst(Func<List<PhotoModel>, List<PhotoModel>> change) =>
        _beforeNextSave = () =>
        {
            Photos = change(Photos);
            CatalogExists = true;
            _version++;
        };

    public Task<PhotoCatalog> LoadCatalogAsync(CancellationToken cancellationToken = default)
    {
        CatalogLoads++;
        if (LoadFailure != null)
            throw LoadFailure;

        return Task.FromResult(new PhotoCatalog(Photos.ToList(), CatalogExists ? _version.ToString() : null));
    }

    public Task<string> SaveCatalogAsync(IReadOnlyList<PhotoModel> photos, string? expectedVersion, CancellationToken cancellationToken = default)
    {
        if (SaveFailure != null)
            throw SaveFailure;

        var hook = _beforeNextSave;
        _beforeNextSave = null;
        hook?.Invoke();

        var current = CatalogExists ? _version.ToString() : null;
        if (expectedVersion != current)
            throw new PhotoCatalogConflictException();

        Photos = [.. photos];
        CatalogExists = true;
        _version++;
        CatalogSaves++;
        return Task.FromResult(_version.ToString());
    }

    public Task<string> SaveImageAsync(string name, byte[] jpeg, CancellationToken cancellationToken = default)
    {
        if (FailImage(name))
            throw new IOException($"Storage refused {name}.");

        var url = BaseUrl + name;
        Images[url] = jpeg;
        return Task.FromResult(url);
    }

    public Task DeleteImageAsync(string url, CancellationToken cancellationToken = default)
    {
        Images.Remove(url);
        DeletedImages.Add(url);
        return Task.CompletedTask;
    }
}

/// <summary>A clock that only moves when the test moves it.</summary>
public sealed class ManualTimeProvider(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; private set; } = start;

    public override DateTimeOffset GetUtcNow() => Now;

    public void Advance(TimeSpan by) => Now += by;
}
