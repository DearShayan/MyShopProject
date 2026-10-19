using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Models;

namespace ShopProject.Web.Data;

/// <summary>
/// Fills every brand series with multiple real model SKUs (not one placeholder).
/// </summary>
public static class CatalogModelSeeder
{
    private const int MinModelsPerSeries = 5;

    public static async Task EnsureEverySeriesHasModelsAsync(ApplicationDbContext db)
    {
        var roots = await db.Categories
            .AsNoTracking()
            .Where(c => c.ParentId == null && c.IsActive)
            .Select(c => new { c.Id, c.Name })
            .ToListAsync();
        var rootIds = roots.Select(r => r.Id).ToHashSet();
        var rootById = roots.ToDictionary(r => r.Id);

        var brands = await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentId != null && rootIds.Contains(c.ParentId.Value))
            .Select(c => new { c.Id, c.Name, ParentId = c.ParentId!.Value })
            .ToListAsync();
        var brandIds = brands.Select(b => b.Id).ToHashSet();
        var brandById = brands.ToDictionary(b => b.Id);

        var seriesList = await db.Categories
            .Where(c => c.IsActive && c.ParentId != null && brandIds.Contains(c.ParentId.Value))
            .ToListAsync();

        var seriesIds = seriesList.Select(s => s.Id).ToList();
        var allProducts = await db.Products.ToListAsync();
        var byName = allProducts
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        var bySeries = allProducts
            .GroupBy(p => p.CategoryId)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Retire bare "{Brand} {Series}" placeholders once real models exist.
        foreach (var series in seriesList)
        {
            if (!brandById.TryGetValue(series.ParentId!.Value, out var brand))
                continue;
            var placeholder = $"{brand.Name} {series.Name}";
            if (byName.TryGetValue(placeholder, out var p) && p.CategoryId == series.Id)
                p.IsActive = false;
        }

        foreach (var series in seriesList)
        {
            if (!brandById.TryGetValue(series.ParentId!.Value, out var brand))
                continue;
            if (!rootById.TryGetValue(brand.ParentId, out var root))
                continue;

            if (!bySeries.TryGetValue(series.Id, out var existing))
            {
                existing = [];
                bySeries[series.Id] = existing;
            }

            var models = BuildModels(root.Name, brand.Name, series.Name);
            if (models.Count == 0)
                continue;

            foreach (var model in models)
            {
                if (byName.TryGetValue(model.Name, out var match))
                {
                    match.CategoryId = series.Id;
                    match.Description = model.Description;
                    match.Price = model.Price;
                    match.Stock = model.Stock;
                    match.ImageUrl = ImgForRoot(root.Name);
                    match.IsActive = true;
                    if (!existing.Contains(match))
                        existing.Add(match);
                }
                else
                {
                    var created = new Product
                    {
                        Name = model.Name,
                        Description = model.Description,
                        Price = model.Price,
                        Stock = model.Stock,
                        CategoryId = series.Id,
                        ImageUrl = ImgForRoot(root.Name),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    db.Products.Add(created);
                    byName[model.Name] = created;
                    existing.Add(created);
                }
            }

            var activeCount = existing.Count(p => p.IsActive);
            if (activeCount < MinModelsPerSeries)
            {
                for (var i = activeCount + 1; i <= MinModelsPerSeries; i++)
                {
                    var name = $"{brand.Name} {series.Name} Config {i}";
                    if (byName.ContainsKey(name))
                        continue;
                    var created = new Product
                    {
                        Name = name,
                        Description = $"{brand.Name} {series.Name} configuration {i}.",
                        Price = BasePrice(root.Name) + i * 40m,
                        Stock = 12 + i,
                        CategoryId = series.Id,
                        ImageUrl = ImgForRoot(root.Name),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };
                    db.Products.Add(created);
                    byName[name] = created;
                    existing.Add(created);
                }
            }
        }

        await db.SaveChangesAsync();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> BuildModels(
        string root, string brand, string series)
    {
        var key = $"{root}|{brand}|{series}";
        if (ExplicitModels.TryGetValue(key, out var explicitList))
            return explicitList.Select(m => (m.Name, m.Desc, m.Price, m.Stock)).ToList();

        return root switch
        {
            "GPU" => GpuModels(brand, series),
            "CPU" => CpuModels(brand, series),
            "RAM" => RamModels(brand, series),
            "SSD" => SsdModels(brand, series),
            "Motherboard" => MbModels(brand, series),
            "Power" => PsuModels(brand, series),
            "Cooling" => CoolModels(brand, series),
            "Laptops" => LaptopModels(brand, series),
            "Gaming PCs" => DesktopModels(brand, series),
            _ => GenericModels(brand, series, root)
        };
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> GpuModels(string brand, string series)
    {
        // Reference chips by series family
        string[] chips = series switch
        {
            "GeForce RTX 50" or "GeForce RTX SUPER" =>
                ["RTX 5090", "RTX 5080", "RTX 5070 Ti", "RTX 5070", "RTX 5060 Ti", "RTX 5060"],
            "GeForce RTX 40" =>
                ["RTX 4090", "RTX 4080 Super", "RTX 4080", "RTX 4070 Ti Super", "RTX 4070 Ti", "RTX 4070 Super", "RTX 4070", "RTX 4060 Ti 16GB", "RTX 4060 Ti", "RTX 4060"],
            "GeForce RTX 30" =>
                ["RTX 3090 Ti", "RTX 3090", "RTX 3080 Ti", "RTX 3080", "RTX 3070 Ti", "RTX 3070", "RTX 3060 Ti", "RTX 3060"],
            "GeForce RTX 20" =>
                ["RTX 2080 Ti", "RTX 2080 Super", "RTX 2080", "RTX 2070 Super", "RTX 2070", "RTX 2060 Super", "RTX 2060"],
            "GeForce GTX 16" =>
                ["GTX 1660 Ti", "GTX 1660 Super", "GTX 1660", "GTX 1650 Super", "GTX 1650"],
            "GeForce GTX 10" =>
                ["GTX 1080 Ti", "GTX 1080", "GTX 1070 Ti", "GTX 1070", "GTX 1060 6GB", "GTX 1050 Ti"],
            "GeForce Founders Edition" =>
                ["RTX 4090 FE", "RTX 4080 Super FE", "RTX 4070 Super FE", "RTX 4060 Ti FE", "RTX 5090 FE", "RTX 5080 FE"],
            "GeForce RTX Laptop" =>
                ["RTX 4090 Laptop", "RTX 4080 Laptop", "RTX 4070 Laptop", "RTX 4060 Laptop", "RTX 4050 Laptop", "RTX 5080 Laptop"],
            "Radeon RX 9000" or "Radeon RX XT" or "Radeon RX GRE" =>
                ["RX 9070 XT", "RX 9070", "RX 9060 XT", "RX 9060", "RX 9050"],
            "Radeon RX 7000" =>
                ["RX 7900 XTX", "RX 7900 XT", "RX 7900 GRE", "RX 7800 XT", "RX 7700 XT", "RX 7600 XT", "RX 7600"],
            "Radeon RX 6000" =>
                ["RX 6950 XT", "RX 6900 XT", "RX 6800 XT", "RX 6800", "RX 6750 XT", "RX 6700 XT", "RX 6650 XT", "RX 6600"],
            "Radeon RX 5000" =>
                ["RX 5700 XT", "RX 5700", "RX 5600 XT", "RX 5500 XT", "RX 5300"],
            "Radeon RX 500" =>
                ["RX 590", "RX 580", "RX 570", "RX 560", "RX 550"],
            "Radeon RX Laptop" =>
                ["RX 7900M", "RX 7800M", "RX 7700S", "RX 7600M XT", "RX 7600S"],
            _ => PartnerGpuChips(series)
        };

        var list = new List<(string, string, decimal, int)>();
        var i = 0;
        foreach (var chip in chips)
        {
            i++;
            var name = brand is "NVIDIA" or "AMD"
                ? (series.StartsWith("GeForce", StringComparison.Ordinal) || series.StartsWith("Radeon", StringComparison.Ordinal)
                    ? (series.Contains("Founders", StringComparison.OrdinalIgnoreCase) || chip.EndsWith("FE", StringComparison.Ordinal)
                        ? $"NVIDIA {chip}"
                        : brand == "NVIDIA" ? $"GeForce {chip}" : $"Radeon {chip}")
                    : $"{brand} {series} {chip}")
                : $"{brand} {series} {chip}";

            // Clean NVIDIA/AMD naming
            if (brand == "NVIDIA" && !name.StartsWith("GeForce", StringComparison.Ordinal) && !name.StartsWith("NVIDIA", StringComparison.Ordinal))
                name = chip.StartsWith("RTX", StringComparison.Ordinal) || chip.StartsWith("GTX", StringComparison.Ordinal)
                    ? $"GeForce {chip}"
                    : name;
            if (brand == "AMD" && !name.StartsWith("Radeon", StringComparison.Ordinal))
                name = chip.StartsWith("RX", StringComparison.Ordinal) ? $"Radeon {chip}" : name;
            if (brand is not ("NVIDIA" or "AMD"))
                name = $"{brand} {series} {chip}";

            list.Add((
                name,
                $"{brand} {series} — {chip} graphics card.",
                GpuPrice(chip) + PartnerPremium(brand, series),
                8 + (i % 20)));
        }

        return list;
    }

    private static string[] PartnerGpuChips(string series) =>
    [
        "RTX 4090", "RTX 4080 Super", "RTX 4070 Ti Super", "RTX 4070 Super", "RTX 4060 Ti",
        "RTX 5080", "RTX 5070", "RX 7900 XTX", "RX 7800 XT", "RX 7600"
    ];

    private static decimal GpuPrice(string chip) => chip switch
    {
        var c when c.Contains("5090") => 1999m,
        var c when c.Contains("5080") => 999m,
        var c when c.Contains("5070 Ti") => 749m,
        var c when c.Contains("5070") => 549m,
        var c when c.Contains("5060") => 349m,
        var c when c.Contains("4090") => 1599m,
        var c when c.Contains("4080") => 999m,
        var c when c.Contains("4070 Ti") => 749m,
        var c when c.Contains("4070") => 549m,
        var c when c.Contains("4060 Ti") => 399m,
        var c when c.Contains("4060") => 299m,
        var c when c.Contains("4050") => 249m,
        var c when c.Contains("3090") => 899m,
        var c when c.Contains("3080") => 599m,
        var c when c.Contains("3070") => 399m,
        var c when c.Contains("3060") => 279m,
        var c when c.Contains("2080") => 349m,
        var c when c.Contains("2070") => 279m,
        var c when c.Contains("2060") => 199m,
        var c when c.Contains("1660") => 159m,
        var c when c.Contains("1650") => 129m,
        var c when c.Contains("1080") => 199m,
        var c when c.Contains("1070") => 149m,
        var c when c.Contains("1060") => 119m,
        var c when c.Contains("7900 XTX") => 899m,
        var c when c.Contains("7900") => 749m,
        var c when c.Contains("7800") => 499m,
        var c when c.Contains("7700") => 399m,
        var c when c.Contains("7600") => 269m,
        var c when c.Contains("9070") => 599m,
        var c when c.Contains("9060") => 349m,
        var c when c.Contains("6950") || c.Contains("6900") => 499m,
        var c when c.Contains("6800") => 399m,
        var c when c.Contains("6700") => 299m,
        var c when c.Contains("6600") => 199m,
        _ => 329m
    };

    private static decimal PartnerPremium(string brand, string series) =>
        (brand, series) switch
        {
            (_, "ROG Strix" or "ROG Astral" or "ROG Matrix" or "Suprim" or "Suprim Liquid" or "Suprim X" or "Aorus Master" or "Aorus Xtreme" or "Aorus Waterforce") => 80m,
            (_, "TUF Gaming" or "Gaming X Trio" or "Gaming Trio" or "Gaming X" or "Gaming OC" or "Aorus Elite") => 40m,
            (_, "Ventus" or "Ventus 2X" or "Ventus 3X" or "Dual" or "Eagle" or "Eagle OC" or "Phoenix" or "Prime") => 10m,
            _ => 25m
        };

    private static List<(string Name, string Description, decimal Price, int Stock)> CpuModels(string brand, string series)
    {
        string[] skus = (brand, series) switch
        {
            ("Intel", "Core Ultra 9") => ["Core Ultra 9 285K", "Core Ultra 9 285", "Core Ultra 9 185H", "Core Ultra 9 275HX", "Core Ultra 9 288V"],
            ("Intel", "Core Ultra 7") => ["Core Ultra 7 265K", "Core Ultra 7 265KF", "Core Ultra 7 255H", "Core Ultra 7 155H", "Core Ultra 7 258V"],
            ("Intel", "Core Ultra 5") => ["Core Ultra 5 245K", "Core Ultra 5 245KF", "Core Ultra 5 225H", "Core Ultra 5 125H", "Core Ultra 5 228V"],
            ("Intel", "Core Ultra 3") => ["Core Ultra 3 205", "Core Ultra 3 100U", "Core Ultra 3 205H", "Core Ultra 3 210H", "Core Ultra 3 220U"],
            ("Intel", "Core Ultra Series 2") => ["Core Ultra 9 285K", "Core Ultra 7 265K", "Core Ultra 5 245K", "Core Ultra 7 255HX", "Core Ultra 5 225U"],
            ("Intel", "Core Ultra Series 1") => ["Core Ultra 9 185H", "Core Ultra 7 155H", "Core Ultra 5 125H", "Core Ultra 7 165H", "Core Ultra 5 135U"],
            ("Intel", "Core i9") or ("Intel", "Core i9 K / KS") => ["Core i9-14900K", "Core i9-14900KS", "Core i9-14900F", "Core i9-13900K", "Core i9-13900KS", "Core i9-12900K"],
            ("Intel", "Core i7") or ("Intel", "Core i7 K") => ["Core i7-14700K", "Core i7-14700KF", "Core i7-14700F", "Core i7-13700K", "Core i7-13700F", "Core i7-12700K"],
            ("Intel", "Core i5") or ("Intel", "Core i5 K") => ["Core i5-14600K", "Core i5-14600KF", "Core i5-14400F", "Core i5-13600K", "Core i5-13400F", "Core i5-12600K"],
            ("Intel", "Core i3") => ["Core i3-14100", "Core i3-14100F", "Core i3-13100", "Core i3-13100F", "Core i3-12100F"],
            ("Intel", "Pentium Gold") => ["Pentium Gold G7400", "Pentium Gold G6900", "Pentium Gold G6405", "Pentium Gold G6505", "Pentium Gold G6605"],
            ("Intel", "Celeron") => ["Celeron G6900", "Celeron G5920", "Celeron G5905", "Celeron N5105", "Celeron N4500"],
            ("AMD", "Ryzen 9") => ["Ryzen 9 9950X", "Ryzen 9 9900X", "Ryzen 9 7950X", "Ryzen 9 7900X", "Ryzen 9 7950X3D", "Ryzen 9 7900X3D"],
            ("AMD", "Ryzen 7") => ["Ryzen 7 9700X", "Ryzen 7 7800X3D", "Ryzen 7 7700X", "Ryzen 7 7700", "Ryzen 7 5800X3D", "Ryzen 7 5700X"],
            ("AMD", "Ryzen 5") => ["Ryzen 5 9600X", "Ryzen 5 7600X", "Ryzen 5 7600", "Ryzen 5 7500F", "Ryzen 5 5600X", "Ryzen 5 5500"],
            ("AMD", "Ryzen 3") => ["Ryzen 3 8300G", "Ryzen 3 5300G", "Ryzen 3 4100", "Ryzen 3 3200G", "Ryzen 3 3100"],
            ("AMD", "Ryzen 9000") => ["Ryzen 9 9950X", "Ryzen 9 9900X", "Ryzen 7 9700X", "Ryzen 5 9600X", "Ryzen 9 9950X3D"],
            ("AMD", "Ryzen 7000") => ["Ryzen 9 7950X", "Ryzen 9 7900X", "Ryzen 7 7700X", "Ryzen 5 7600X", "Ryzen 5 7500F"],
            ("AMD", "Ryzen 5000") => ["Ryzen 9 5950X", "Ryzen 9 5900X", "Ryzen 7 5800X3D", "Ryzen 7 5700X", "Ryzen 5 5600X"],
            ("AMD", "Ryzen X3D") => ["Ryzen 7 9800X3D", "Ryzen 7 7800X3D", "Ryzen 9 7950X3D", "Ryzen 9 7900X3D", "Ryzen 5 5600X3D", "Ryzen 7 5800X3D"],
            ("AMD", "Ryzen Threadripper") => ["Threadripper 7970X", "Threadripper 7960X", "Threadripper 7980X", "Threadripper 3970X", "Threadripper 3960X"],
            ("AMD", "Ryzen Threadripper PRO") => ["Threadripper PRO 7995WX", "Threadripper PRO 7985WX", "Threadripper PRO 7975WX", "Threadripper PRO 5965WX", "Threadripper PRO 5955WX"],
            ("AMD", "Ryzen AI") or ("AMD", "Ryzen AI 300") => ["Ryzen AI 9 HX 370", "Ryzen AI 9 365", "Ryzen AI 7 350", "Ryzen AI 5 340", "Ryzen AI 9 HX 375"],
            ("AMD", "Athlon") => ["Athlon 3000G", "Athlon Gold 3150G", "Athlon Silver 3050GE", "Athlon 200GE", "Athlon 300GE"],
            _ => Enumerable.Range(1, 6).Select(i => $"{series} {brand} SKU {i}").ToArray()
        };

        return skus.Select((s, idx) => (
            s.StartsWith("Core", StringComparison.Ordinal) || s.StartsWith("Ryzen", StringComparison.Ordinal) || s.StartsWith("Threadripper", StringComparison.Ordinal) || s.StartsWith("Pentium", StringComparison.Ordinal) || s.StartsWith("Celeron", StringComparison.Ordinal) || s.StartsWith("Athlon", StringComparison.Ordinal)
                ? s
                : $"{brand} {s}",
            $"{brand} {series} desktop processor — {s}.",
            99m + idx * 55m + (series.Contains('9') || series.Contains("Ultra 9") || series.Contains("Threadripper") ? 200m : 0m),
            10 + idx * 3
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> RamModels(string brand, string series)
    {
        var kits = new[]
        {
            ("16GB (2x8)", 5600, 69m),
            ("32GB (2x16)", 6000, 119m),
            ("32GB (2x16)", 6400, 139m),
            ("48GB (2x24)", 6000, 169m),
            ("64GB (2x32)", 6000, 219m),
            ("96GB (2x48)", 6400, 329m)
        };

        return kits.Select((k, idx) => (
            $"{brand} {series} {k.Item1} {k.Item2}MT/s",
            $"{brand} {series} DDR kit — {k.Item1} @ {k.Item2}MT/s.",
            k.Item3 + (series.Contains("Dominator", StringComparison.OrdinalIgnoreCase) || series.Contains("Royal", StringComparison.OrdinalIgnoreCase) ? 40m : 0m),
            20 + idx * 4
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> SsdModels(string brand, string series)
    {
        var caps = new[] { ("500GB", 59m), ("1TB", 89m), ("2TB", 149m), ("4TB", 279m), ("8TB", 499m) };
        return caps.Select((c, idx) => (
            $"{brand} {series} {c.Item1}",
            $"{brand} {series} NVMe/SATA SSD — {c.Item1}.",
            c.Item2 + (series.Contains("PRO", StringComparison.OrdinalIgnoreCase) || series.Contains("T70", StringComparison.OrdinalIgnoreCase) || series.Contains("540", StringComparison.OrdinalIgnoreCase) ? 30m : 0m),
            18 + idx * 5
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> MbModels(string brand, string series)
    {
        var boards = new[]
        {
            ("Z790", "ATX", 279m),
            ("B760", "ATX", 179m),
            ("Z890", "ATX", 329m),
            ("B850", "ATX", 219m),
            ("X670E", "ATX", 299m),
            ("B650", "ATX", 189m),
            ("X870E", "ATX", 349m),
            ("B650", "mATX", 159m)
        };

        return boards.Select((b, idx) => (
            $"{brand} {series} {b.Item1} {b.Item2}",
            $"{brand} {series} {b.Item1} {b.Item2} motherboard.",
            b.Item3 + (series.Contains("Maximus", StringComparison.OrdinalIgnoreCase) || series.Contains("Godlike", StringComparison.OrdinalIgnoreCase) || series.Contains("Xtreme", StringComparison.OrdinalIgnoreCase) ? 120m : 0m),
            12 + idx * 2
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> PsuModels(string brand, string series)
    {
        var watts = new[] { (550, 79m), (650, 99m), (750, 119m), (850, 149m), (1000, 189m), (1200, 249m), (1600, 349m) };
        return watts.Select((w, idx) => (
            $"{brand} {series} {w.Item1}W",
            $"{brand} {series} {w.Item1}W modular power supply.",
            w.Item2 + (series.Contains("Titanium", StringComparison.OrdinalIgnoreCase) || series.Contains("TX", StringComparison.OrdinalIgnoreCase) || series.Contains("T2", StringComparison.OrdinalIgnoreCase) ? 60m : 0m),
            15 + idx * 3
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> CoolModels(string brand, string series)
    {
        string[] sizes;
        if (series.Contains("Fan", StringComparison.OrdinalIgnoreCase) || series.Contains("P12", StringComparison.OrdinalIgnoreCase) || series.Contains("P14", StringComparison.OrdinalIgnoreCase) || series.Contains("Mobius", StringComparison.OrdinalIgnoreCase) || series.Contains("Sickle", StringComparison.OrdinalIgnoreCase) || series.Contains("Wings", StringComparison.OrdinalIgnoreCase) || series.Contains("NF-", StringComparison.OrdinalIgnoreCase) || series.Contains("QL", StringComparison.OrdinalIgnoreCase) || series.Contains("RX", StringComparison.OrdinalIgnoreCase) || series.Contains("AF", StringComparison.OrdinalIgnoreCase) || series.Contains("F120", StringComparison.OrdinalIgnoreCase))
            sizes = ["120mm Single", "120mm 3-Pack", "140mm Single", "140mm 3-Pack", "RGB 120mm 3-Pack"];
        else if (series.Contains("Liquid", StringComparison.OrdinalIgnoreCase) || series.Contains("Kraken", StringComparison.OrdinalIgnoreCase) || series.Contains("iCUE", StringComparison.OrdinalIgnoreCase) || series.Contains("Loop", StringComparison.OrdinalIgnoreCase) || series.Contains("MasterLiquid", StringComparison.OrdinalIgnoreCase) || series.Contains("H150", StringComparison.OrdinalIgnoreCase) || series.Contains("H100", StringComparison.OrdinalIgnoreCase))
            sizes = ["240mm", "280mm", "360mm", "420mm", "240mm White", "360mm White"];
        else
            sizes = ["Standard", "Chromax/Black", "SE", "Dual Fan", "Compact"];

        return sizes.Select((s, idx) => (
            $"{brand} {series} {s}",
            $"{brand} {series} — {s}.",
            39m + idx * 25m,
            20 + idx * 4
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> LaptopModels(string brand, string series)
    {
        var configs = new[]
        {
            ("RTX 4050 / 16GB", 999m),
            ("RTX 4060 / 16GB", 1299m),
            ("RTX 4070 / 32GB", 1699m),
            ("RTX 4080 / 32GB", 2299m),
            ("RTX 4090 / 64GB", 2999m),
            ("Ryzen AI / RTX 4060", 1399m)
        };

        return configs.Select((c, idx) => (
            $"{brand} {series} ({c.Item1})",
            $"{brand} {series} gaming laptop — {c.Item1}.",
            c.Item2,
            6 + idx * 2
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> DesktopModels(string brand, string series)
    {
        var configs = new[]
        {
            ("RTX 4060 / Ryzen 5", 1099m),
            ("RTX 4070 / Ryzen 7", 1599m),
            ("RTX 4070 Ti / Core i7", 1899m),
            ("RTX 4080 Super / Ryzen 7", 2499m),
            ("RTX 4090 / Core i9", 3299m),
            ("RTX 5080 / Ryzen 9", 2899m)
        };

        return configs.Select((c, idx) => (
            $"{brand} {series} ({c.Item1})",
            $"{brand} {series} prebuilt — {c.Item1}.",
            c.Item2,
            5 + idx * 2
        )).ToList();
    }

    private static List<(string Name, string Description, decimal Price, int Stock)> GenericModels(string brand, string series, string root) =>
        Enumerable.Range(1, MinModelsPerSeries).Select(i => (
            $"{brand} {series} Model {i}",
            $"{brand} {series} from the {root} catalog.",
            BasePrice(root) + i * 50m,
            10 + i
        )).ToList();

    private static decimal BasePrice(string root) => root.ToLowerInvariant() switch
    {
        "gaming pcs" => 1299m,
        "laptops" => 1099m,
        "gpu" => 399m,
        "cpu" => 249m,
        "ram" => 99m,
        "ssd" => 89m,
        "motherboard" => 179m,
        "power" => 119m,
        "cooling" => 79m,
        _ => 149m
    };

    private static string ImgForRoot(string rootName) => rootName.ToLowerInvariant() switch
    {
        "gaming pcs" => "https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "laptops" => "https://images.unsplash.com/photo-1603302576837-37561b2e2302?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "gpu" => "https://images.unsplash.com/photo-1591488320449-011701bb6704?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "cpu" => "https://images.unsplash.com/photo-1591799264318-7e6ef8ddb7ea?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "ram" => "https://images.unsplash.com/photo-1562976540-1502c2145186?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "ssd" => "https://images.unsplash.com/photo-1597872200969-2b65d196ce9a?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "motherboard" => "https://images.unsplash.com/photo-1518770660439-4636190af475?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "power" => "https://images.unsplash.com/photo-1555617981-dac3880eac6e?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        "cooling" => "https://images.unsplash.com/photo-1587202372634-32705e3bf49c?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
        _ => "https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D"
    };

    private static readonly Dictionary<string, (string Name, string Desc, decimal Price, int Stock)[]> ExplicitModels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["GPU|NVIDIA|GeForce RTX 40"] =
        [
            ("GeForce RTX 4090 24GB", "Flagship Ada 4K/8K ray tracing.", 1599m, 8),
            ("GeForce RTX 4080 Super 16GB", "High-end 4K Ada refresh.", 999m, 10),
            ("GeForce RTX 4080 16GB", "Ada high-end 4K card.", 949m, 9),
            ("GeForce RTX 4070 Ti Super 16GB", "1440p/4K sweet-spot Ti Super.", 799m, 12),
            ("GeForce RTX 4070 Ti 12GB", "Strong 1440p ultra card.", 699m, 14),
            ("GeForce RTX 4070 Super 12GB", "Best-value 1440p Ada.", 599m, 18),
            ("GeForce RTX 4070 12GB", "Efficient 1440p gaming.", 549m, 20),
            ("GeForce RTX 4060 Ti 16GB", "Vram-heavy 1080p/1440p.", 449m, 22),
            ("GeForce RTX 4060 Ti 8GB", "Efficient 1080p/1440p.", 399m, 26),
            ("GeForce RTX 4060 8GB", "1080p high-refresh value.", 299m, 30)
        ],
        ["GPU|NVIDIA|GeForce RTX 50"] =
        [
            ("GeForce RTX 5090 32GB", "Halo Blackwell flagship.", 1999m, 5),
            ("GeForce RTX 5080 16GB", "High-end Blackwell.", 999m, 8),
            ("GeForce RTX 5070 Ti 16GB", "Upper mid-range Blackwell.", 749m, 10),
            ("GeForce RTX 5070 12GB", "Mainstream Blackwell.", 549m, 14),
            ("GeForce RTX 5060 Ti 16GB", "Value Blackwell Ti.", 429m, 16),
            ("GeForce RTX 5060 Ti 8GB", "Value Blackwell Ti 8GB.", 379m, 18),
            ("GeForce RTX 5060 8GB", "Entry Blackwell gaming.", 299m, 22)
        ]
    };
}
