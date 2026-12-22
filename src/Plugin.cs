using Jellyfin.Data.Enums;
using MediaBrowser.Common.Api;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;
using MediaBrowser.Model.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Familia;

public sealed class Plugin(IApplicationPaths paths, IXmlSerializer xml)
    : BasePlugin<BasePluginConfiguration>(paths, xml), IHasWebPages
{
    public override string Name => "Familia";
    public override Guid Id => new("873e494d-8442-434a-ad9c-276bb2130850");
    public IEnumerable<PluginPageInfo> GetPages() =>
        [new() { Name = Name, EmbeddedResourcePath = "Familia.panel.html",
                 EnableInMainMenu = true, MenuIcon = "family_restroom" }];
}

[ApiController, Route("Familia"), Authorize(Policy = Policies.RequiresElevation)]
public sealed class FamiliaController(ILibraryManager library, IUserManager users) : ControllerBase
{
    private static readonly SemaphoreSlim Writes = new(1);
    private static readonly string[] Tags = ["familia_children", "familia_teen", "familia_adult"];
    private static readonly StringComparer IgnoreCase = StringComparer.OrdinalIgnoreCase;
    private static readonly BaseItemKind[] Types = [
        BaseItemKind.Movie, BaseItemKind.Series, BaseItemKind.Video, BaseItemKind.MusicVideo,
        BaseItemKind.Audio, BaseItemKind.AudioBook, BaseItemKind.Book, BaseItemKind.Photo,
        BaseItemKind.Trailer, BaseItemKind.Recording];

    private static bool Managed(string t) => Tags.Contains(t, IgnoreCase);
    private static int Level(BaseItem item)
    {
        var labels = item.Tags.Where(Managed).ToArray();
        return labels.Length == 1 ? Array.FindIndex(Tags, t => IgnoreCase.Equals(t, labels[0])) : -1;
    }

    [HttpGet("Items")]
    public IActionResult Items()
    {
        var items = library.GetItemList(new InternalItemsQuery
        {
            Recursive = true, IsVirtualItem = false, IncludeItemTypes = Types
        });
        return Ok(items.Select(i => new {
            i.Id, i.Name, Year = i.ProductionYear, Rating = i.OfficialRating,
            Kind = i.GetBaseItemKind().ToString(), Level = Level(i)
        }).OrderBy(i => i.Name));
    }

    [HttpPost("Items/{id:guid}/{level:int}/{previous:int}")]
    public async Task<IActionResult> Classify(Guid id, int level, int previous)
    {
        if (level is < -1 or > 2) return BadRequest();
        await Writes.WaitAsync(HttpContext.RequestAborted);
        try
        {
            var item = library.GetItemById(id);
            if (item == null || !Types.Contains(item.GetBaseItemKind())) return NotFound();
            if (Level(item) != previous) return Conflict();
            var old = item.Tags;
            item.Tags = old.Where(t => !Managed(t)).Concat(level < 0 ? [] : new[]{ Tags[level] }).ToArray();
            try { await item.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, CancellationToken.None); }
            catch { item.Tags = old; throw; }
            return NoContent();
        }
        finally { Writes.Release(); }
    }

    private static int Profile(UserPolicy p)
    {
        if (p.AllowedTags.Any(t => !Managed(t))) return -1;
        for (int n = 0; n <= 2; n++)
        {
            if (p.AllowedTags.ToHashSet(IgnoreCase).SetEquals(n == 2 ? [] : Tags.Take(n+1))
                && p.BlockedTags.Where(Managed).ToHashSet(IgnoreCase).SetEquals(Tags.Skip(n+1)))
                return n;
        }
        return -1;
    }

    [HttpGet("Profiles")]
    public IActionResult Profiles() => Ok(users.Users.Select(u => {
        var policy = users.GetUserDto(u).Policy;
        return new { u.Id, Name = u.Username, HasImage = u.ProfileImage != null, Admin = policy.IsAdministrator, Level = Profile(policy) };
    }).ToArray());

    [HttpPost("Profiles/{id:guid}/{level:int}")]
    public async Task<IActionResult> Assign(Guid id, int level)
    {
        if (level is < 0 or > 2) return BadRequest();
        await Writes.WaitAsync(HttpContext.RequestAborted);
        try
        {
            var user = users.GetUserById(id);
            if (user == null) return NotFound();
            var policy = users.GetUserDto(user).Policy;
            if (policy.IsAdministrator || Profile(policy) < 0) return Conflict();
            policy.AllowedTags = level == 2 ? [] : Tags.Take(level+1).ToArray();
            policy.BlockedTags = policy.BlockedTags.Where(t => !Managed(t)).Concat(Tags.Skip(level+1)).ToArray();
            await users.UpdatePolicyAsync(id, policy);
            return NoContent();
        }
        finally { Writes.Release(); }
    }
}
