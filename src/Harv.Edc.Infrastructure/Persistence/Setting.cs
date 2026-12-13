using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Settings;
using Harv.Edc.Infrastructure.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class Setting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public sealed class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("Settings");
        builder.HasKey(setting => setting.Key);
        builder.Property(setting => setting.Key).HasMaxLength(100).ValueGeneratedNever();
        builder.Property(setting => setting.Value).IsRequired().HasMaxLength(4000);
    }
}

public sealed class SettingsStore(EdcDbContext db) : ISettingsStore
{
    public async Task<string?> GetAsync(string key, CancellationToken cancellationToken = default) =>
        await db.Set<Setting>().AsNoTracking().Where(setting => setting.Key == key)
            .Select(setting => setting.Value).SingleOrDefaultAsync(cancellationToken);

    public async Task SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        var setting = await db.Set<Setting>().SingleOrDefaultAsync(item => item.Key == key, cancellationToken);
        if (setting is null)
            db.Add(new Setting { Key = key, Value = value });
        else
            setting.Value = value;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task SetManyAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken = default)
    {
        var keys = values.Keys.ToArray();
        var existing = await db.Set<Setting>().Where(setting => keys.Contains(setting.Key)).ToDictionaryAsync(setting => setting.Key, cancellationToken);
        foreach (var (key, value) in values)
        {
            if (existing.TryGetValue(key, out var setting))
                setting.Value = value;
            else
                db.Add(new Setting { Key = key, Value = value });
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class CompanyNameProvider(ISettingsStore settings, IOptions<BrandingOptions> defaults) : ICompanyNameProvider
{
    public async Task<string> GetAsync(CancellationToken cancellationToken = default) =>
        await settings.GetAsync(SettingKeys.CompanyName, cancellationToken) ?? defaults.Value.CompanyName;
}
