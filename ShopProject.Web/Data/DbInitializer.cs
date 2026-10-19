using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShopProject.Web.Models;

namespace ShopProject.Web.Data;

public static class DbInitializer
{
    private static readonly string[] RetiredCategoryNames =
    [
        "Apparel", "Desk", "Kitchen", "Living", "Bath", "Travel",
        "Monitors", "Peripherals", "Components", "Graphics Cards",
        "Vanguard", "Pulse", "CoreShift", "FrostCore", "AirForge", "Aorus"
    ];

    private static readonly string[] RetiredProductNames =
    [
        "Quantum 27 240Hz",
        "UltraWide 34 OLED",
        "Strike Pro Keyboard",
        "AeroGrip Wireless Mouse"
    ];

    private static readonly (string Name, string Description)[] RootCategories =
    [
        ("Gaming PCs", "Prebuilt towers ready for high-FPS play"),
        ("Laptops", "Portable machines built for games on the go"),
        ("GPU", "Graphics cards for ray tracing and high refresh rates"),
        ("CPU", "Processors for gaming, streaming, and heavy workloads"),
        ("RAM", "DDR5 kits tuned for low latency and high bandwidth"),
        ("SSD", "NVMe storage for fast loads and game installs"),
        ("Motherboard", "Boards that host your CPU, RAM, and expansion"),
        ("Power", "PSUs sized for modern GPUs and overclocks"),
        ("Cooling", "Air and AIO coolers that keep thermals in check")
    ];

    private static readonly (string Root, string Brand, string Description)[] BrandCategories =
    [
        ("Gaming PCs", "ASUS", "ROG and TUF prebuilt systems"),
        ("Gaming PCs", "MSI", "Aegis and Codex towers"),
        ("Gaming PCs", "Alienware", "High-end Dell gaming desktops"),
        ("Gaming PCs", "Lenovo", "Legion desktop builds"),
        ("Laptops", "ASUS", "ROG and TUF gaming notebooks"),
        ("Laptops", "MSI", "Thin and Raider gaming laptops"),
        ("Laptops", "Lenovo", "Legion portable gaming"),
        ("Laptops", "Razer", "Blade gaming ultrabooks"),
        ("Laptops", "Acer", "Predator and Nitro lines"),
        ("GPU", "NVIDIA", "GeForce desktop GPUs"),
        ("GPU", "AMD", "Radeon desktop GPUs"),
        ("GPU", "ASUS", "ROG and TUF graphics cards"),
        ("GPU", "MSI", "Gaming X and Ventus cards"),
        ("GPU", "Gigabyte", "Aorus and Gaming OC cards"),
        ("CPU", "Intel", "Core desktop processors"),
        ("CPU", "AMD", "Ryzen desktop processors"),
        ("RAM", "Corsair", "Vengeance DDR5 kits"),
        ("RAM", "G.Skill", "Trident Z5 and Flare X5"),
        ("RAM", "Kingston", "Fury Beast DDR5"),
        ("RAM", "Crucial", "Pro and Ballistix-class kits"),
        ("RAM", "TeamGroup", "T-Force gaming memory"),
        ("SSD", "Samsung", "990 Pro and popular NVMe drives"),
        ("SSD", "WD", "Black SN850X gaming SSDs"),
        ("SSD", "Crucial", "T700 and P3 Plus"),
        ("SSD", "Kingston", "KC3000 and NV2"),
        ("SSD", "Seagate", "FireCuda NVMe"),
        ("Motherboard", "ASUS", "ROG and TUF boards"),
        ("Motherboard", "MSI", "MAG and MPG boards"),
        ("Motherboard", "Gigabyte", "Aorus and Gaming boards"),
        ("Motherboard", "ASRock", "Steel Legend and Phantom"),
        ("Power", "Corsair", "RMx and HX modular PSUs"),
        ("Power", "Seasonic", "Focus and Prime units"),
        ("Power", "be quiet!", "Straight Power and Pure Power"),
        ("Power", "Cooler Master", "MWE and V series"),
        ("Power", "EVGA", "SuperNOVA PSU line"),
        ("Cooling", "NZXT", "Kraken AIO coolers"),
        ("Cooling", "Corsair", "iCUE AIO and air coolers"),
        ("Cooling", "Noctua", "Premium air coolers"),
        ("Cooling", "be quiet!", "Dark Rock and Pure Rock"),
        ("Cooling", "Arctic", "Liquid Freezer and P fans"),
        ("Cooling", "Cooler Master", "MasterLiquid and Hyper")
    ];

    private static readonly (string Root, string Brand, string Series, string Description)[] SeriesCategories =
    [
        // Gaming PCs — ASUS
        ("Gaming PCs", "ASUS", "ROG Strix", "Enthusiast ROG prebuilts"),
        ("Gaming PCs", "ASUS", "ROG G Series", "ROG G desktop line"),
        ("Gaming PCs", "ASUS", "ROG GT Series", "Compact ROG GT towers"),
        ("Gaming PCs", "ASUS", "ROG Huracan", "ROG Huracan gaming desktops"),
        ("Gaming PCs", "ASUS", "ROG Strix G15CF", "ROG Strix G15CF towers"),
        ("Gaming PCs", "ASUS", "ROG Strix GA35", "ROG Strix GA35 towers"),
        ("Gaming PCs", "ASUS", "TUF Gaming", "Durable mid-range towers"),
        ("Gaming PCs", "ASUS", "TUF A Series", "TUF A value desktops"),
        ("Gaming PCs", "ASUS", "TUF GT Series", "TUF GT gaming desktops"),
        // Gaming PCs — MSI
        ("Gaming PCs", "MSI", "Aegis", "Compact high-FPS desktops"),
        ("Gaming PCs", "MSI", "Aegis Ti", "Titanium Aegis flagships"),
        ("Gaming PCs", "MSI", "Aegis R", "Aegis R series"),
        ("Gaming PCs", "MSI", "Codex", "Full-size performance PCs"),
        ("Gaming PCs", "MSI", "Codex R", "Codex R series"),
        ("Gaming PCs", "MSI", "Infinite", "Infinite series towers"),
        ("Gaming PCs", "MSI", "Infinite RS", "Infinite RS towers"),
        ("Gaming PCs", "MSI", "Trident", "Small-form Trident PCs"),
        ("Gaming PCs", "MSI", "Trident AS", "Trident AS series"),
        ("Gaming PCs", "MSI", "MEG", "MEG Extreme desktops"),
        ("Gaming PCs", "MSI", "MAG", "MAG value gaming desktops"),
        ("Gaming PCs", "MSI", "Creator", "Creator desktop PCs"),
        // Gaming PCs — Alienware
        ("Gaming PCs", "Alienware", "Aurora", "Flagship Alienware desktops"),
        ("Gaming PCs", "Alienware", "Aurora R Series", "Current Aurora generation"),
        ("Gaming PCs", "Alienware", "Area-51", "Extreme chassis builds"),
        ("Gaming PCs", "Alienware", "Area-51m", "Desktop-class Area-51m"),
        ("Gaming PCs", "Alienware", "Aurora Ryzen Edition", "AMD Aurora builds"),
        ("Gaming PCs", "Alienware", "Aurora R16", "Aurora R16 generation"),
        ("Gaming PCs", "Alienware", "Aurora R15", "Aurora R15 generation"),
        // Gaming PCs — Lenovo
        ("Gaming PCs", "Lenovo", "Legion Tower", "Legion desktop systems"),
        ("Gaming PCs", "Lenovo", "Legion Tower 7i", "Legion Tower 7i flagship"),
        ("Gaming PCs", "Lenovo", "Legion Tower 5i", "Legion Tower 5i"),
        ("Gaming PCs", "Lenovo", "Legion T Series", "Legion T towers"),
        ("Gaming PCs", "Lenovo", "LOQ Desktop", "Value Legion-class towers"),
        ("Gaming PCs", "Lenovo", "IdeaCentre Gaming", "IdeaCentre gaming desktops"),
        ("Gaming PCs", "Lenovo", "IdeaCentre Gaming 5", "IdeaCentre Gaming 5"),

        // Laptops — ASUS
        ("Laptops", "ASUS", "ROG Zephyrus", "Thin high-refresh ROG notebooks"),
        ("Laptops", "ASUS", "ROG Zephyrus G14", "Zephyrus G14"),
        ("Laptops", "ASUS", "ROG Zephyrus G16", "Zephyrus G16"),
        ("Laptops", "ASUS", "ROG Zephyrus Duo", "Dual-screen Zephyrus Duo"),
        ("Laptops", "ASUS", "ROG Strix", "ROG Strix gaming laptops"),
        ("Laptops", "ASUS", "ROG Strix G", "ROG Strix G series"),
        ("Laptops", "ASUS", "ROG Strix Scar", "ROG Strix Scar"),
        ("Laptops", "ASUS", "ROG Flow", "Convertible ROG Flow"),
        ("Laptops", "ASUS", "ROG Flow X13", "ROG Flow X13"),
        ("Laptops", "ASUS", "ROG Flow X16", "ROG Flow X16"),
        ("Laptops", "ASUS", "ROG Flow Z13", "ROG Flow Z13 tablet"),
        ("Laptops", "ASUS", "ROG Scar", "Scar high-power line"),
        ("Laptops", "ASUS", "TUF Gaming", "Rugged gaming laptops"),
        ("Laptops", "ASUS", "TUF A Series", "TUF A value notebooks"),
        ("Laptops", "ASUS", "TUF F Series", "TUF F series notebooks"),
        ("Laptops", "ASUS", "TUF Dash", "TUF Dash thin gaming"),
        // Laptops — MSI
        ("Laptops", "MSI", "Titan", "Titan flagship gaming"),
        ("Laptops", "MSI", "Raider", "Desktop-replacement MSI laptops"),
        ("Laptops", "MSI", "Stealth", "Thin Stealth gaming"),
        ("Laptops", "MSI", "Vector", "Vector performance line"),
        ("Laptops", "MSI", "Crosshair", "Crosshair gaming notebooks"),
        ("Laptops", "MSI", "Pulse", "Pulse gaming notebooks"),
        ("Laptops", "MSI", "Sword", "Sword value gaming"),
        ("Laptops", "MSI", "Katana", "Katana mid-range"),
        ("Laptops", "MSI", "Thin", "Portable MSI gaming"),
        ("Laptops", "MSI", "Cyborg", "Cyborg entry gaming"),
        ("Laptops", "MSI", "Alpha", "AMD Alpha gaming"),
        ("Laptops", "MSI", "Delta", "Delta AMD gaming"),
        ("Laptops", "MSI", "GF Series", "GF value gaming"),
        ("Laptops", "MSI", "GP Series", "GP performance gaming"),
        // Laptops — Lenovo
        ("Laptops", "Lenovo", "Legion 9", "Flagship Legion 9"),
        ("Laptops", "Lenovo", "Legion Pro", "Creator and FPS Legion notebooks"),
        ("Laptops", "Lenovo", "Legion Pro 7", "Legion Pro 7"),
        ("Laptops", "Lenovo", "Legion Pro 5", "Legion Pro 5"),
        ("Laptops", "Lenovo", "Legion Slim", "Slim Legion notebooks"),
        ("Laptops", "Lenovo", "Legion Slim 7", "Legion Slim 7"),
        ("Laptops", "Lenovo", "Legion Slim 5", "Legion Slim 5"),
        ("Laptops", "Lenovo", "Legion 7", "Flagship Legion 7"),
        ("Laptops", "Lenovo", "Legion 5", "Core Legion 5 line"),
        ("Laptops", "Lenovo", "LOQ", "Budget Legion gaming"),
        ("Laptops", "Lenovo", "LOQ 15", "LOQ 15 series"),
        ("Laptops", "Lenovo", "IdeaPad Gaming", "IdeaPad Gaming series"),
        ("Laptops", "Lenovo", "IdeaPad Gaming 3", "IdeaPad Gaming 3"),
        // Laptops — Razer
        ("Laptops", "Razer", "Blade 14", "Compact Razer Blade"),
        ("Laptops", "Razer", "Blade 15", "Classic Blade 15"),
        ("Laptops", "Razer", "Blade 16", "QHD Razer Blade"),
        ("Laptops", "Razer", "Blade 18", "Desktop-replacement Blade"),
        ("Laptops", "Razer", "Blade Stealth", "Ultrabook Blade Stealth"),
        ("Laptops", "Razer", "Blade Advanced", "Blade Advanced editions"),
        ("Laptops", "Razer", "Blade Base", "Blade Base editions"),
        // Laptops — Acer
        ("Laptops", "Acer", "Predator Helios", "Helios gaming line"),
        ("Laptops", "Acer", "Predator Helios 16", "Helios 16"),
        ("Laptops", "Acer", "Predator Helios 18", "Helios 18"),
        ("Laptops", "Acer", "Predator Helios Neo", "Helios Neo value"),
        ("Laptops", "Acer", "Predator Triton", "Thin Triton line"),
        ("Laptops", "Acer", "Predator Triton 14", "Triton 14"),
        ("Laptops", "Acer", "Predator Triton 16", "Triton 16"),
        ("Laptops", "Acer", "Nitro", "Value Acer gaming"),
        ("Laptops", "Acer", "Nitro V", "Nitro V series"),
        ("Laptops", "Acer", "Nitro 16", "Nitro 16"),
        ("Laptops", "Acer", "Nitro 17", "Nitro 17"),
        ("Laptops", "Acer", "Aspire", "Aspire everyday / light gaming"),

        // GPU — NVIDIA
        ("GPU", "NVIDIA", "GeForce RTX 50", "Latest GeForce generation"),
        ("GPU", "NVIDIA", "GeForce RTX 40", "Ada Lovelace generation"),
        ("GPU", "NVIDIA", "GeForce RTX 30", "Ampere generation"),
        ("GPU", "NVIDIA", "GeForce RTX 20", "Turing RTX generation"),
        ("GPU", "NVIDIA", "GeForce GTX 16", "Turing GTX value"),
        ("GPU", "NVIDIA", "GeForce GTX 10", "Pascal GTX generation"),
        ("GPU", "NVIDIA", "GeForce RTX Laptop", "Mobile GeForce GPUs"),
        ("GPU", "NVIDIA", "GeForce RTX SUPER", "SUPER refresh cards"),
        ("GPU", "NVIDIA", "GeForce Founders Edition", "NVIDIA FE cards"),
        // GPU — AMD
        ("GPU", "AMD", "Radeon RX 9000", "Next Radeon generation"),
        ("GPU", "AMD", "Radeon RX 7000", "RDNA 3 gaming cards"),
        ("GPU", "AMD", "Radeon RX 6000", "RDNA 2 generation"),
        ("GPU", "AMD", "Radeon RX 5000", "RDNA first gen"),
        ("GPU", "AMD", "Radeon RX 500", "Polaris value"),
        ("GPU", "AMD", "Radeon RX Laptop", "Mobile Radeon GPUs"),
        ("GPU", "AMD", "Radeon RX XT", "XT high-bin Radeon"),
        ("GPU", "AMD", "Radeon RX GRE", "Golden Rabbit Edition"),
        // GPU — ASUS
        ("GPU", "ASUS", "ROG Strix", "Premium ASUS cards"),
        ("GPU", "ASUS", "ROG Strix LC", "Liquid-cooled ROG Strix"),
        ("GPU", "ASUS", "ROG Astral", "Flagship Astral cards"),
        ("GPU", "ASUS", "ROG Matrix", "ROG Matrix extreme"),
        ("GPU", "ASUS", "TUF Gaming", "Tough ASUS cards"),
        ("GPU", "ASUS", "Dual", "ASUS Dual fan cards"),
        ("GPU", "ASUS", "Phoenix", "Compact Phoenix cards"),
        ("GPU", "ASUS", "Prime", "ASUS Prime cards"),
        ("GPU", "ASUS", "KO", "Knockout edition cards"),
        ("GPU", "ASUS", "Noctua Edition", "ASUS x Noctua cards"),
        ("GPU", "ASUS", "Turbo", "Blower Turbo cards"),
        // GPU — MSI
        ("GPU", "MSI", "Suprim", "Flagship Suprim cards"),
        ("GPU", "MSI", "Suprim Liquid", "Liquid-cooled Suprim"),
        ("GPU", "MSI", "Suprim X", "Suprim X overclocked"),
        ("GPU", "MSI", "Gaming X Trio", "Triple-fan Gaming X Trio"),
        ("GPU", "MSI", "Gaming X Slim", "Slim Gaming X cards"),
        ("GPU", "MSI", "Gaming X", "Gaming X dual/triple"),
        ("GPU", "MSI", "Gaming Trio", "Gaming Trio series"),
        ("GPU", "MSI", "Ventus", "Clean Ventus cards"),
        ("GPU", "MSI", "Ventus 2X", "Ventus 2X dual-fan"),
        ("GPU", "MSI", "Ventus 3X", "Ventus 3X triple-fan"),
        ("GPU", "MSI", "Shadow", "Shadow series cards"),
        ("GPU", "MSI", "Armor", "Armor series cards"),
        ("GPU", "MSI", "Mech", "Mech series cards"),
        ("GPU", "MSI", "Low Profile", "LP MSI cards"),
        ("GPU", "MSI", "Expert", "Expert workstation-leaning"),
        ("GPU", "MSI", "Classic", "Classic series cards"),
        // GPU — Gigabyte
        ("GPU", "Gigabyte", "Aorus Master", "Flagship Aorus Master"),
        ("GPU", "Gigabyte", "Aorus Xtreme", "Aorus Xtreme waterforce"),
        ("GPU", "Gigabyte", "Aorus Elite", "Aorus Elite cards"),
        ("GPU", "Gigabyte", "Aorus Waterforce", "Aorus AIO cards"),
        ("GPU", "Gigabyte", "Gaming OC", "Overclocked Gaming OC"),
        ("GPU", "Gigabyte", "Windforce", "Windforce cooling line"),
        ("GPU", "Gigabyte", "Eagle", "Eagle value cards"),
        ("GPU", "Gigabyte", "Eagle OC", "Eagle OC cards"),
        ("GPU", "Gigabyte", "Vision", "Creator Vision cards"),
        ("GPU", "Gigabyte", "Aero", "Creator Aero cards"),
        ("GPU", "Gigabyte", "Turbo", "Blower Turbo cards"),

        // CPU — Intel
        ("CPU", "Intel", "Core Ultra 9", "Top Core Ultra desktop"),
        ("CPU", "Intel", "Core Ultra 7", "High Core Ultra desktop"),
        ("CPU", "Intel", "Core Ultra 5", "Mainstream Core Ultra"),
        ("CPU", "Intel", "Core Ultra 3", "Entry Core Ultra"),
        ("CPU", "Intel", "Core Ultra Series 2", "Arrow Lake / Series 2"),
        ("CPU", "Intel", "Core Ultra Series 1", "Meteor Lake Series 1"),
        ("CPU", "Intel", "Core i9", "Flagship Core i9"),
        ("CPU", "Intel", "Core i7", "Enthusiast Core i7"),
        ("CPU", "Intel", "Core i5", "Mainstream Core i5"),
        ("CPU", "Intel", "Core i3", "Entry Core i3"),
        ("CPU", "Intel", "Core i9 K / KS", "Unlocked K/KS Core i9"),
        ("CPU", "Intel", "Core i7 K", "Unlocked Core i7 K"),
        ("CPU", "Intel", "Core i5 K", "Unlocked Core i5 K"),
        ("CPU", "Intel", "Pentium Gold", "Entry Pentium Gold"),
        ("CPU", "Intel", "Celeron", "Budget Celeron"),
        // CPU — AMD
        ("CPU", "AMD", "Ryzen 9", "Top-tier Ryzen 9"),
        ("CPU", "AMD", "Ryzen 7", "Enthusiast Ryzen 7"),
        ("CPU", "AMD", "Ryzen 5", "Mainstream Ryzen 5"),
        ("CPU", "AMD", "Ryzen 3", "Entry Ryzen 3"),
        ("CPU", "AMD", "Ryzen 9000", "Zen 5 desktop"),
        ("CPU", "AMD", "Ryzen 7000", "Zen 4 desktop"),
        ("CPU", "AMD", "Ryzen 5000", "Zen 3 desktop"),
        ("CPU", "AMD", "Ryzen X3D", "3D V-Cache gaming CPUs"),
        ("CPU", "AMD", "Ryzen Threadripper", "HEDT Threadripper"),
        ("CPU", "AMD", "Ryzen Threadripper PRO", "Workstation Threadripper PRO"),
        ("CPU", "AMD", "Ryzen AI", "Ryzen AI desktop/mobile APUs"),
        ("CPU", "AMD", "Ryzen AI 300", "Strix Point Ryzen AI 300"),
        ("CPU", "AMD", "Athlon", "Budget Athlon"),

        // RAM — Corsair
        ("RAM", "Corsair", "Dominator Titanium", "Flagship Dominator Titanium"),
        ("RAM", "Corsair", "Dominator Platinum", "Dominator Platinum RGB"),
        ("RAM", "Corsair", "Dominator RGB", "Classic Dominator RGB"),
        ("RAM", "Corsair", "Vengeance RGB", "Vengeance RGB DDR5"),
        ("RAM", "Corsair", "Vengeance RGB RS", "Vengeance RGB RS"),
        ("RAM", "Corsair", "Vengeance RGB RT", "Vengeance RGB RT"),
        ("RAM", "Corsair", "Vengeance DDR5", "Vengeance non-RGB DDR5"),
        ("RAM", "Corsair", "Vengeance LPX", "Low-profile Vengeance"),
        ("RAM", "Corsair", "Vengeance RT", "AMD-optimized Vengeance RT"),
        ("RAM", "Corsair", "Vengeance SODIMM", "Laptop Vengeance"),
        // RAM — G.Skill
        ("RAM", "G.Skill", "Trident Z5 Royal", "Luxury Trident Z5 Royal"),
        ("RAM", "G.Skill", "Trident Z5 RGB", "Trident Z5 RGB"),
        ("RAM", "G.Skill", "Trident Z5 Neo", "AMD EXPO Trident Z5 Neo"),
        ("RAM", "G.Skill", "Trident Z5", "Trident Z5 non-RGB"),
        ("RAM", "G.Skill", "Trident Z Royal", "Classic Trident Z Royal"),
        ("RAM", "G.Skill", "Trident Z RGB", "Classic Trident Z RGB"),
        ("RAM", "G.Skill", "Flare X5", "AMD-tuned Flare X5"),
        ("RAM", "G.Skill", "Ripjaws S5", "Ripjaws S5 value"),
        ("RAM", "G.Skill", "Ripjaws V", "Ripjaws V DDR4"),
        ("RAM", "G.Skill", "Aegis", "Budget Aegis kits"),
        ("RAM", "G.Skill", "Eco", "Low-power Eco kits"),
        // RAM — Kingston
        ("RAM", "Kingston", "Fury Renegade RGB", "RGB Renegade"),
        ("RAM", "Kingston", "Fury Renegade", "High-bin Renegade"),
        ("RAM", "Kingston", "Fury Beast RGB", "RGB Beast"),
        ("RAM", "Kingston", "Fury Beast", "Solid Fury Beast"),
        ("RAM", "Kingston", "Fury Impact", "SODIMM Fury Impact"),
        ("RAM", "Kingston", "Fury Impact RGB", "RGB SODIMM Impact"),
        ("RAM", "Kingston", "ValueRAM", "OEM ValueRAM"),
        ("RAM", "Kingston", "Server Premier", "Server Premier ECC"),
        // RAM — Crucial
        ("RAM", "Crucial", "Pro Overclocking", "Pro OC kits"),
        ("RAM", "Crucial", "Pro DDR5", "Crucial Pro DDR5"),
        ("RAM", "Crucial", "Pro DDR4", "Crucial Pro DDR4"),
        ("RAM", "Crucial", "Ballistix", "Ballistix gaming legacy"),
        ("RAM", "Crucial", "Basics", "Crucial Basics kits"),
        ("RAM", "Crucial", "CT Series", "CT OEM modules"),
        // RAM — TeamGroup
        ("RAM", "TeamGroup", "T-Force Delta RGB", "Delta RGB"),
        ("RAM", "TeamGroup", "T-Force Delta Alpha", "Delta Alpha"),
        ("RAM", "TeamGroup", "T-Force Vulcan", "Vulcan gaming"),
        ("RAM", "TeamGroup", "T-Force Vulcan Z", "Vulcan Z"),
        ("RAM", "TeamGroup", "T-Force Night Hawk", "Night Hawk RGB"),
        ("RAM", "TeamGroup", "T-Force Xtreem", "Xtreem high-bin"),
        ("RAM", "TeamGroup", "T-Create Expert", "Creator T-Create"),
        ("RAM", "TeamGroup", "Elite", "Elite value kits"),
        ("RAM", "TeamGroup", "Elite Plus", "Elite Plus kits"),

        // SSD — Samsung
        ("SSD", "Samsung", "9100 PRO", "Gen5 9100 PRO"),
        ("SSD", "Samsung", "990 PRO", "Flagship 990 PRO"),
        ("SSD", "Samsung", "990 EVO Plus", "990 EVO Plus"),
        ("SSD", "Samsung", "990 EVO", "990 EVO"),
        ("SSD", "Samsung", "980 PRO", "980 PRO Gen4"),
        ("SSD", "Samsung", "980", "980 Gen3/4 value"),
        ("SSD", "Samsung", "970 EVO Plus", "970 EVO Plus"),
        ("SSD", "Samsung", "870 EVO", "SATA 870 EVO"),
        ("SSD", "Samsung", "870 QVO", "High-capacity QVO"),
        ("SSD", "Samsung", "860 EVO", "Legacy 860 EVO"),
        ("SSD", "Samsung", "T7 Shield", "Portable T7 Shield"),
        // SSD — WD
        ("SSD", "WD", "Black SN850X", "Flagship SN850X"),
        ("SSD", "WD", "Black SN770", "SN770 gaming"),
        ("SSD", "WD", "Black SN7100", "SN7100 series"),
        ("SSD", "WD", "Black SN850", "SN850 previous gen"),
        ("SSD", "WD", "Black SN750", "SN750 gaming"),
        ("SSD", "WD", "Blue SN580", "Blue SN580 value"),
        ("SSD", "WD", "Blue SN570", "Blue SN570"),
        ("SSD", "WD", "Blue SA510", "SATA SA510"),
        ("SSD", "WD", "Green", "Green budget SSD"),
        ("SSD", "WD", "Red SN700", "NAS Red SN700"),
        // SSD — Crucial
        ("SSD", "Crucial", "T705", "Gen5 T705"),
        ("SSD", "Crucial", "T700", "Gen5 T700"),
        ("SSD", "Crucial", "T500", "Gen4 T500"),
        ("SSD", "Crucial", "P5 Plus", "P5 Plus Gen4"),
        ("SSD", "Crucial", "P3 Plus", "P3 Plus value Gen4"),
        ("SSD", "Crucial", "P3", "P3 QLC value"),
        ("SSD", "Crucial", "MX500", "SATA MX500"),
        ("SSD", "Crucial", "BX500", "SATA BX500"),
        // SSD — Kingston
        ("SSD", "Kingston", "Fury Renegade", "Fury Renegade NVMe"),
        ("SSD", "Kingston", "KC3000", "KC3000 high-speed"),
        ("SSD", "Kingston", "KC2500", "KC2500 Gen3"),
        ("SSD", "Kingston", "NV3", "NV3 value Gen4"),
        ("SSD", "Kingston", "NV2", "NV2 budget"),
        ("SSD", "Kingston", "NV1", "NV1 entry"),
        ("SSD", "Kingston", "A400", "SATA A400"),
        ("SSD", "Kingston", "KC600", "SATA KC600"),
        ("SSD", "Kingston", "XS2000", "Portable XS2000"),
        // SSD — Seagate
        ("SSD", "Seagate", "FireCuda 540", "Gen5 FireCuda 540"),
        ("SSD", "Seagate", "FireCuda 530", "FireCuda 530"),
        ("SSD", "Seagate", "FireCuda 520", "FireCuda 520"),
        ("SSD", "Seagate", "FireCuda 520N", "FireCuda with heatsink"),
        ("SSD", "Seagate", "FireCuda 510", "FireCuda 510"),
        ("SSD", "Seagate", "BarraCuda", "BarraCuda SATA SSD"),
        ("SSD", "Seagate", "BarraCuda Q5", "BarraCuda Q5"),
        ("SSD", "Seagate", "IronWolf 525", "NAS IronWolf SSD"),
        ("SSD", "Seagate", "Game Drive", "Game Drive portable"),

        // Motherboard — ASUS
        ("Motherboard", "ASUS", "ROG Maximus", "Intel ROG Maximus"),
        ("Motherboard", "ASUS", "ROG Crosshair", "AMD ROG Crosshair"),
        ("Motherboard", "ASUS", "ROG Strix", "ROG Strix AMD/Intel"),
        ("Motherboard", "ASUS", "ROG Strix B", "ROG Strix B-series"),
        ("Motherboard", "ASUS", "ROG Strix X", "ROG Strix X-series"),
        ("Motherboard", "ASUS", "ROG Strix Z", "ROG Strix Z-series"),
        ("Motherboard", "ASUS", "TUF Gaming", "TUF Gaming boards"),
        ("Motherboard", "ASUS", "Prime", "Prime mainstream boards"),
        ("Motherboard", "ASUS", "ProArt", "ProArt creator boards"),
        ("Motherboard", "ASUS", "Expedition", "Expedition value boards"),
        ("Motherboard", "ASUS", "Workstation", "Workstation boards"),
        // Motherboard — MSI
        ("Motherboard", "MSI", "MEG", "MEG Extreme boards"),
        ("Motherboard", "MSI", "MEG Godlike", "MEG Godlike flagship"),
        ("Motherboard", "MSI", "MEG Ace", "MEG Ace"),
        ("Motherboard", "MSI", "MPG", "MPG mid-high boards"),
        ("Motherboard", "MSI", "MAG", "MAG value gaming"),
        ("Motherboard", "MSI", "PRO", "PRO productivity boards"),
        ("Motherboard", "MSI", "Creator", "Creator workstation boards"),
        ("Motherboard", "MSI", "BTF", "Back-connect BTF boards"),
        // Motherboard — Gigabyte
        ("Motherboard", "Gigabyte", "Aorus Xtreme", "Aorus Xtreme flagship"),
        ("Motherboard", "Gigabyte", "Aorus Master", "Aorus Master"),
        ("Motherboard", "Gigabyte", "Aorus Elite", "Aorus Elite"),
        ("Motherboard", "Gigabyte", "Aorus Pro", "Aorus Pro"),
        ("Motherboard", "Gigabyte", "Aorus Ultra", "Aorus Ultra"),
        ("Motherboard", "Gigabyte", "Gaming X", "Gaming X series"),
        ("Motherboard", "Gigabyte", "UD", "UD mainstream"),
        ("Motherboard", "Gigabyte", "Eagle", "Eagle value boards"),
        ("Motherboard", "Gigabyte", "Aero", "Creator Aero boards"),
        // Motherboard — ASRock
        ("Motherboard", "ASRock", "Taichi", "Taichi enthusiast"),
        ("Motherboard", "ASRock", "Taichi Lite", "Taichi Lite"),
        ("Motherboard", "ASRock", "Phantom Gaming", "Phantom Gaming"),
        ("Motherboard", "ASRock", "Steel Legend", "Steel Legend"),
        ("Motherboard", "ASRock", "PG Riptide", "Riptide gaming"),
        ("Motherboard", "ASRock", "PG Lightning", "Lightning gaming"),
        ("Motherboard", "ASRock", "Pro RS", "Pro RS boards"),
        ("Motherboard", "ASRock", "LiveMixer", "Creator LiveMixer"),
        ("Motherboard", "ASRock", "Challenge", "Challenge value"),
        ("Motherboard", "ASRock", "Aqua", "Aqua water-cooling boards"),

        // Power — Corsair
        ("Power", "Corsair", "AX Series", "Titanium AX"),
        ("Power", "Corsair", "HXi Series", "Platinum HXi"),
        ("Power", "Corsair", "HX Series", "Platinum HX"),
        ("Power", "Corsair", "RMx Shift", "Side-connector RMx Shift"),
        ("Power", "Corsair", "RMx Series", "Gold RMx"),
        ("Power", "Corsair", "RM Series", "Gold RM"),
        ("Power", "Corsair", "CX Series", "Bronze CX"),
        ("Power", "Corsair", "CV Series", "CV value"),
        ("Power", "Corsair", "SF Series", "SFX SF units"),
        ("Power", "Corsair", "TX Series", "TX Gold"),
        // Power — Seasonic
        ("Power", "Seasonic", "Prime TX", "Titanium Prime TX"),
        ("Power", "Seasonic", "Prime PX", "Platinum Prime PX"),
        ("Power", "Seasonic", "Prime GX", "Gold Prime GX"),
        ("Power", "Seasonic", "Prime Fanless", "Fanless Prime"),
        ("Power", "Seasonic", "Focus GX", "Gold Focus GX"),
        ("Power", "Seasonic", "Focus PX", "Platinum Focus PX"),
        ("Power", "Seasonic", "Focus SGX", "SFX Focus SGX"),
        ("Power", "Seasonic", "Core GX", "Core GX value"),
        ("Power", "Seasonic", "Vertex", "Vertex ATX 3.x"),
        ("Power", "Seasonic", "Vertex GX", "Vertex GX Gold"),
        // Power — be quiet!
        ("Power", "be quiet!", "Dark Power", "Flagship Dark Power"),
        ("Power", "be quiet!", "Dark Power Pro", "Dark Power Pro"),
        ("Power", "be quiet!", "Straight Power", "Straight Power"),
        ("Power", "be quiet!", "Pure Power", "Pure Power"),
        ("Power", "be quiet!", "System Power", "System Power value"),
        ("Power", "be quiet!", "SFX L Power", "SFX-L units"),
        ("Power", "be quiet!", "Power Zone", "Power Zone modular"),
        // Power — Cooler Master
        ("Power", "Cooler Master", "X Silent Magic", "Silent Magic line"),
        ("Power", "Cooler Master", "V Platinum", "V Platinum"),
        ("Power", "Cooler Master", "V Gold", "V Gold"),
        ("Power", "Cooler Master", "V SFX Gold", "SFX V Gold"),
        ("Power", "Cooler Master", "MWE Gold", "MWE Gold"),
        ("Power", "Cooler Master", "MWE Bronze", "MWE Bronze"),
        ("Power", "Cooler Master", "GX III", "GX III Gold"),
        ("Power", "Cooler Master", "G Gold", "G Gold series"),
        // Power — EVGA
        ("Power", "EVGA", "SuperNOVA T2", "Titanium T2"),
        ("Power", "EVGA", "SuperNOVA P2", "Platinum P2"),
        ("Power", "EVGA", "SuperNOVA G7", "Gold G7"),
        ("Power", "EVGA", "SuperNOVA G6", "Gold G6"),
        ("Power", "EVGA", "SuperNOVA G5", "Gold G5"),
        ("Power", "EVGA", "SuperNOVA G3", "Gold G3"),
        ("Power", "EVGA", "SuperNOVA GM", "SFX SuperNOVA GM"),
        ("Power", "EVGA", "BQ Series", "BQ Bronze"),
        ("Power", "EVGA", "W1 Series", "W1 value"),

        // Cooling — NZXT
        ("Cooling", "NZXT", "Kraken Elite", "Kraken Elite AIO"),
        ("Cooling", "NZXT", "Kraken", "Kraken AIO"),
        ("Cooling", "NZXT", "Kraken 2023", "Kraken 2023 refresh"),
        ("Cooling", "NZXT", "Kraken X", "Kraken X series"),
        ("Cooling", "NZXT", "Kraken Z", "Kraken Z LCD"),
        ("Cooling", "NZXT", "T120", "T120 air"),
        ("Cooling", "NZXT", "T120 RGB", "T120 RGB air"),
        ("Cooling", "NZXT", "T120 White", "T120 White"),
        ("Cooling", "NZXT", "F Series Fans", "F-series case fans"),
        ("Cooling", "NZXT", "F120 RGB", "F120 RGB fans"),
        // Cooling — Corsair
        ("Cooling", "Corsair", "iCUE Link Titan", "Titan AIO"),
        ("Cooling", "Corsair", "iCUE Link H Series", "iCUE Link AIO"),
        ("Cooling", "Corsair", "iCUE H Series", "Classic iCUE AIO"),
        ("Cooling", "Corsair", "iCUE H150i", "H150i 360mm"),
        ("Cooling", "Corsair", "iCUE H100i", "H100i 240mm"),
        ("Cooling", "Corsair", "A500", "A500 dual-tower"),
        ("Cooling", "Corsair", "XC7", "XC7 CPU water block"),
        ("Cooling", "Corsair", "QL / LL Fans", "RGB fan kits"),
        ("Cooling", "Corsair", "RX Fans", "RX series fans"),
        ("Cooling", "Corsair", "AF Fans", "AF series fans"),
        // Cooling — Noctua
        ("Cooling", "Noctua", "NH-D15", "NH-D15 dual-tower"),
        ("Cooling", "Noctua", "NH-D15 G2", "NH-D15 G2"),
        ("Cooling", "Noctua", "NH-D12", "NH-D12 series"),
        ("Cooling", "Noctua", "NH-U12", "NH-U12 U-type"),
        ("Cooling", "Noctua", "NH-U12A", "NH-U12A"),
        ("Cooling", "Noctua", "NH-U9", "Compact NH-U9"),
        ("Cooling", "Noctua", "NH-L9", "Low-profile NH-L9"),
        ("Cooling", "Noctua", "NH-P1", "Passive NH-P1"),
        ("Cooling", "Noctua", "NF Fans", "NF case fans"),
        ("Cooling", "Noctua", "NF-A12x25", "NF-A12x25 fans"),
        // Cooling — be quiet!
        ("Cooling", "be quiet!", "Dark Rock Pro", "Dark Rock Pro"),
        ("Cooling", "be quiet!", "Dark Rock", "Dark Rock"),
        ("Cooling", "be quiet!", "Dark Rock Elite", "Dark Rock Elite"),
        ("Cooling", "be quiet!", "Pure Rock", "Pure Rock"),
        ("Cooling", "be quiet!", "Pure Rock 2", "Pure Rock 2"),
        ("Cooling", "be quiet!", "Silent Loop", "Silent Loop AIO"),
        ("Cooling", "be quiet!", "Silent Loop 2", "Silent Loop 2"),
        ("Cooling", "be quiet!", "Pure Loop", "Pure Loop AIO"),
        ("Cooling", "be quiet!", "Pure Loop 2", "Pure Loop 2"),
        ("Cooling", "be quiet!", "Silent Wings", "Silent Wings fans"),
        ("Cooling", "be quiet!", "Light Wings", "Light Wings RGB fans"),
        // Cooling — Arctic
        ("Cooling", "Arctic", "Liquid Freezer III", "Liquid Freezer III"),
        ("Cooling", "Arctic", "Liquid Freezer II", "Liquid Freezer II"),
        ("Cooling", "Arctic", "Liquid Freezer III Pro", "Liquid Freezer III Pro"),
        ("Cooling", "Arctic", "Freezer 36", "Freezer 36 air"),
        ("Cooling", "Arctic", "Freezer 34", "Freezer 34 air"),
        ("Cooling", "Arctic", "Freezer 34 eSports", "Freezer 34 eSports"),
        ("Cooling", "Arctic", "Freezer i35", "Freezer i35"),
        ("Cooling", "Arctic", "Freezer 7", "Freezer 7 compact"),
        ("Cooling", "Arctic", "P Series Fans", "P-series fans"),
        ("Cooling", "Arctic", "P12", "P12 fans"),
        ("Cooling", "Arctic", "P14", "P14 fans"),
        // Cooling — Cooler Master
        ("Cooling", "Cooler Master", "MasterLiquid Atmos", "Atmos AIO"),
        ("Cooling", "Cooler Master", "MasterLiquid", "MasterLiquid AIO"),
        ("Cooling", "Cooler Master", "MasterLiquid 360", "MasterLiquid 360"),
        ("Cooling", "Cooler Master", "MasterLiquid 240", "MasterLiquid 240"),
        ("Cooling", "Cooler Master", "MasterAir", "MasterAir towers"),
        ("Cooling", "Cooler Master", "MasterAir MA612", "MasterAir MA612"),
        ("Cooling", "Cooler Master", "Hyper", "Hyper air coolers"),
        ("Cooling", "Cooler Master", "Hyper 212", "Hyper 212 line"),
        ("Cooling", "Cooler Master", "Hyper 212 Halo", "Hyper 212 Halo"),
        ("Cooling", "Cooler Master", "Mobius Fans", "Mobius fans"),
        ("Cooling", "Cooler Master", "SickleFlow", "SickleFlow fans")
    ];

    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles = { "Admin", "Customer" };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    public static async Task SeedCatalogAsync(ApplicationDbContext db)
    {
        await EnsureGamingCatalogAsync(db);
    }

    public static async Task EnsureGamingCatalogAsync(ApplicationDbContext db)
    {
        var retired = await db.Categories
            .Where(c => RetiredCategoryNames.Contains(c.Name))
            .ToListAsync();

        foreach (var category in retired)
            category.IsActive = false;

        var hardRetiredRoots = new[]
        {
            "Apparel", "Desk", "Kitchen", "Living", "Bath", "Travel",
            "Monitors", "Peripherals"
        };
        var hardIds = retired.Where(c => hardRetiredRoots.Contains(c.Name) && c.ParentId == null)
            .Select(c => c.Id).ToHashSet();

        if (hardIds.Count > 0)
        {
            foreach (var product in await db.Products.Where(p => hardIds.Contains(p.CategoryId)).ToListAsync())
                product.IsActive = false;
        }

        foreach (var product in await db.Products.Where(p => RetiredProductNames.Contains(p.Name)).ToListAsync())
            product.IsActive = false;

        await db.SaveChangesAsync();

        foreach (var (name, description) in RootCategories)
        {
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Name == name && c.ParentId == null);
            if (existing is null)
            {
                db.Categories.Add(new Category
                {
                    Name = name,
                    Description = description,
                    IsActive = true
                });
            }
            else
            {
                existing.Description = description;
                existing.IsActive = true;
                existing.ParentId = null;
            }
        }

        await db.SaveChangesAsync();

        var roots = await db.Categories.Where(c => c.ParentId == null && c.IsActive).ToListAsync();
        int RootId(string name) => roots.First(c => c.Name == name).Id;

        foreach (var (root, brand, description) in BrandCategories)
        {
            var parentId = RootId(root);
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Name == brand && c.ParentId == parentId);
            if (existing is null)
            {
                db.Categories.Add(new Category
                {
                    Name = brand,
                    Description = description,
                    IsActive = true,
                    ParentId = parentId
                });
            }
            else
            {
                existing.Description = description;
                existing.IsActive = true;
                existing.ParentId = parentId;
            }
        }

        await db.SaveChangesAsync();

        var all = await db.Categories.Where(c => c.IsActive).ToListAsync();
        int BrandId(string root, string brand)
        {
            var parentId = all.First(c => c.Name == root && c.ParentId == null).Id;
            return all.First(c => c.Name == brand && c.ParentId == parentId).Id;
        }

        foreach (var (root, brand, series, description) in SeriesCategories)
        {
            var brandId = BrandId(root, brand);
            var existing = await db.Categories.FirstOrDefaultAsync(c => c.Name == series && c.ParentId == brandId);
            if (existing is null)
            {
                db.Categories.Add(new Category
                {
                    Name = series,
                    Description = description,
                    IsActive = true,
                    ParentId = brandId
                });
            }
            else
            {
                existing.Description = description;
                existing.IsActive = true;
                existing.ParentId = brandId;
            }
        }

        await db.SaveChangesAsync();

        all = await db.Categories.Where(c => c.IsActive).ToListAsync();

        int BrandIdFresh(string root, string brand)
        {
            var parentId = all.First(c => c.Name == root && c.ParentId == null).Id;
            return all.First(c => c.Name == brand && c.ParentId == parentId).Id;
        }

        int? SeriesId(string root, string brand, string series)
        {
            var brandId = BrandIdFresh(root, brand);
            return all.FirstOrDefault(c => c.Name == series && c.ParentId == brandId)?.Id;
        }

        string Img(string key) => key switch
        {
            "pc" => "https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "pc2" => "https://images.unsplash.com/photo-1593640408182-31c70c8268f5?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "laptop" => "https://images.unsplash.com/photo-1603302576837-37561b2e2302?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "laptop2" => "https://images.unsplash.com/photo-1496181133206-80ce9b88a853?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "gpu" => "https://images.unsplash.com/photo-1591488320449-011701bb6704?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "gpu2" => "https://images.unsplash.com/photo-1518770660439-4636190af475?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "cpu" => "https://images.unsplash.com/photo-1591799264318-7e6ef8ddb7ea?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "cpu2" => "https://images.unsplash.com/photo-1555617981-dac3880eac6e?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "ram" => "https://images.unsplash.com/photo-1562976540-1502c2145186?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "ssd" => "https://images.unsplash.com/photo-1597872200969-2b65d196ce9a?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "mb" => "https://images.unsplash.com/photo-1518770660439-4636190af475?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "psu" => "https://images.unsplash.com/photo-1555617981-dac3880eac6e?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "cool" => "https://images.unsplash.com/photo-1587202372634-32705e3bf49c?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            _ => "https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=900&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D"
        };

        var catalog = new List<(string Name, string Description, decimal Price, int Stock, int CategoryId, string ImageUrl)>();

        void Add(string name, string desc, decimal price, int stock, int? categoryId, string imgKey)
        {
            if (categoryId is null)
                return;
            catalog.Add((name, desc, price, stock, categoryId.Value, Img(imgKey)));
        }

        // Gaming PCs
        Add("ASUS ROG Strix G15PC", "Ryzen 7, RTX 4070, 32GB — 1440p ultra ready.", 1899m, 12, SeriesId("Gaming PCs", "ASUS", "ROG Strix"), "pc");
        Add("ASUS TUF GT502 Build", "Ryzen 5, RTX 4060, durable TUF chassis.", 1299m, 14, SeriesId("Gaming PCs", "ASUS", "TUF Gaming"), "pc2");
        Add("MSI Aegis R2", "Core i7, RTX 4080, compact Aegis tower.", 2499m, 8, SeriesId("Gaming PCs", "MSI", "Aegis"), "pc");
        Add("MSI Codex R2SE", "Ryzen 7, RTX 4070 Ti, full-size Codex.", 1999m, 10, SeriesId("Gaming PCs", "MSI", "Codex"), "pc2");
        Add("Alienware Aurora R16", "Core i7, RTX 4070, iconic Aurora design.", 1799m, 9, SeriesId("Gaming PCs", "Alienware", "Aurora"), "pc");
        Add("Alienware Area-51 Threadripper", "Extreme multi-GPU ready chassis.", 3499m, 4, SeriesId("Gaming PCs", "Alienware", "Area-51"), "pc2");
        Add("Lenovo Legion Tower 7i", "Core i7, RTX 4070 Super, Legion cooling.", 1899m, 11, SeriesId("Gaming PCs", "Lenovo", "Legion Tower"), "pc");
        Add("Lenovo LOQ Desktop 15IRR9", "Value RTX 4060 starter tower.", 1099m, 16, SeriesId("Gaming PCs", "Lenovo", "LOQ Desktop"), "pc2");

        // Laptops
        Add("ASUS ROG Zephyrus G16", "16\" QHD 240Hz, RTX 4070 laptop GPU.", 1699m, 15, SeriesId("Laptops", "ASUS", "ROG Zephyrus"), "laptop");
        Add("ASUS TUF A15", "15.6\" 144Hz, RTX 4060, TUF durability.", 1199m, 18, SeriesId("Laptops", "ASUS", "TUF Gaming"), "laptop2");
        Add("MSI Raider GE68", "17\" QHD, RTX 4080, desktop replacement.", 2499m, 7, SeriesId("Laptops", "MSI", "Raider"), "laptop");
        Add("MSI Thin GF63", "15.6\" portable RTX 4050 gaming.", 899m, 20, SeriesId("Laptops", "MSI", "Thin"), "laptop2");
        Add("Lenovo Legion Pro 5", "16\" 165Hz, Ryzen 7, RTX 4060.", 1299m, 20, SeriesId("Laptops", "Lenovo", "Legion Pro"), "laptop");
        Add("Lenovo LOQ 15AHP9", "Budget Ryzen 5 + RTX 4050.", 949m, 22, SeriesId("Laptops", "Lenovo", "LOQ"), "laptop2");
        Add("Razer Blade 14", "14\" QHD, RTX 4060, CNC aluminum.", 1999m, 8, SeriesId("Laptops", "Razer", "Blade 14"), "laptop");
        Add("Razer Blade 16", "16\" dual-mode mini-LED, RTX 4070.", 2799m, 6, SeriesId("Laptops", "Razer", "Blade 16"), "laptop2");
        Add("Acer Predator Helios Neo 16", "16\" 165Hz, RTX 4070 Helios.", 1499m, 12, SeriesId("Laptops", "Acer", "Predator Helios"), "laptop");
        Add("Acer Nitro V15", "15.6\" value Nitro RTX 4050.", 849m, 24, SeriesId("Laptops", "Acer", "Nitro"), "laptop2");

        // GPU
        Add("GeForce RTX 4070 Super", "12GB GDDR6X — DLSS and ray tracing.", 599m, 22, SeriesId("GPU", "NVIDIA", "GeForce RTX 40"), "gpu");
        Add("GeForce RTX 4060 Ti", "8GB efficient 1440p card.", 399m, 26, SeriesId("GPU", "NVIDIA", "GeForce RTX 40"), "gpu");
        Add("GeForce RTX 5080", "Next-gen high-end GeForce.", 999m, 10, SeriesId("GPU", "NVIDIA", "GeForce RTX 50"), "gpu");
        Add("GeForce RTX 5070", "Next-gen sweet-spot GeForce.", 549m, 14, SeriesId("GPU", "NVIDIA", "GeForce RTX 50"), "gpu2");
        Add("Radeon RX 7800 XT", "16GB VRAM for smooth 1440p.", 529m, 18, SeriesId("GPU", "AMD", "Radeon RX 7000"), "gpu2");
        Add("Radeon RX 7600", "8GB strong 1080p/1440p value.", 269m, 28, SeriesId("GPU", "AMD", "Radeon RX 7000"), "gpu");
        Add("Radeon RX 9070 XT", "Next Radeon enthusiast card.", 599m, 12, SeriesId("GPU", "AMD", "Radeon RX 9000"), "gpu2");
        Add("Radeon RX 9060", "Next Radeon mid-range card.", 349m, 16, SeriesId("GPU", "AMD", "Radeon RX 9000"), "gpu");
        Add("ASUS ROG Strix RTX 4070 Ti", "Triple-fan ROG Strix cooler.", 749m, 9, SeriesId("GPU", "ASUS", "ROG Strix"), "gpu");
        Add("ASUS ROG Strix RX 7800 XT", "Premium ASUS Radeon card.", 579m, 8, SeriesId("GPU", "ASUS", "ROG Strix"), "gpu2");
        Add("ASUS TUF RTX 4070", "Military-grade TUF dual axial.", 549m, 14, SeriesId("GPU", "ASUS", "TUF Gaming"), "gpu");
        Add("ASUS TUF RTX 4060", "Compact TUF 1080p/1440p card.", 299m, 20, SeriesId("GPU", "ASUS", "TUF Gaming"), "gpu2");
        Add("MSI Gaming X Trio RTX 4070 Super", "Triple-fan Gaming X Trio.", 629m, 11, SeriesId("GPU", "MSI", "Gaming X Trio"), "gpu");
        Add("MSI Gaming X Trio RTX 4080 Super", "High-end Gaming X Trio.", 1049m, 6, SeriesId("GPU", "MSI", "Gaming X Trio"), "gpu2");
        Add("MSI Ventus 2X RTX 4060 Ti", "Clean dual-fan Ventus.", 389m, 18, SeriesId("GPU", "MSI", "Ventus"), "gpu");
        Add("MSI Ventus 3X RTX 4070", "Triple-fan Ventus value.", 529m, 15, SeriesId("GPU", "MSI", "Ventus"), "gpu2");
        Add("Gigabyte Aorus Master RTX 4080", "LCD-edge Aorus Master.", 1199m, 5, SeriesId("GPU", "Gigabyte", "Aorus Master"), "gpu");
        Add("Gigabyte Aorus Master RTX 4070 Ti", "Flagship Aorus cooling.", 799m, 7, SeriesId("GPU", "Gigabyte", "Aorus Master"), "gpu2");
        Add("Gigabyte Gaming OC RTX 4070", "Windforce Gaming OC.", 559m, 13, SeriesId("GPU", "Gigabyte", "Gaming OC"), "gpu");
        Add("Gigabyte Gaming OC RTX 4060", "Compact Gaming OC card.", 289m, 19, SeriesId("GPU", "Gigabyte", "Gaming OC"), "gpu2");

        // CPU
        Add("Core i5-14600K", "14-core mainstream gaming CPU.", 299m, 24, SeriesId("CPU", "Intel", "Core i5"), "cpu2");
        Add("Core i5-14400F", "Value unlocked-free gaming Core i5.", 199m, 30, SeriesId("CPU", "Intel", "Core i5"), "cpu");
        Add("Core i7-14700K", "20-thread high refresh gaming.", 409m, 20, SeriesId("CPU", "Intel", "Core i7"), "cpu2");
        Add("Core i7-14700F", "No-iGPU Core i7 value.", 349m, 18, SeriesId("CPU", "Intel", "Core i7"), "cpu");
        Add("Core i9-14900K", "Flagship multi-core Intel.", 549m, 12, SeriesId("CPU", "Intel", "Core i9"), "cpu2");
        Add("Core i9-14900KS", "Special edition peak clocks.", 689m, 6, SeriesId("CPU", "Intel", "Core i9"), "cpu");
        Add("Core Ultra 7 265K", "Arrow Lake gaming + AI NPU.", 399m, 14, SeriesId("CPU", "Intel", "Core Ultra 7"), "cpu2");
        Add("Core Ultra 9 285K", "Top Core Ultra desktop.", 589m, 8, SeriesId("CPU", "Intel", "Core Ultra 9"), "cpu");
        Add("Ryzen 5 7600", "6-core AM5 value gaming.", 229m, 30, SeriesId("CPU", "AMD", "Ryzen 5"), "cpu");
        Add("Ryzen 5 7600X", "Higher clock Ryzen 5.", 249m, 26, SeriesId("CPU", "AMD", "Ryzen 5"), "cpu2");
        Add("Ryzen 7 7800X3D", "Best gaming 3D V-Cache CPU.", 449m, 24, SeriesId("CPU", "AMD", "Ryzen X3D"), "cpu");
        Add("Ryzen 7 7700X", "Strong streaming Ryzen 7.", 329m, 22, SeriesId("CPU", "AMD", "Ryzen 7"), "cpu2");
        Add("Ryzen 9 7950X", "16-core creator flagship.", 549m, 10, SeriesId("CPU", "AMD", "Ryzen 9"), "cpu");
        Add("Ryzen 9 7900X3D", "12-core V-Cache hybrid.", 529m, 9, SeriesId("CPU", "AMD", "Ryzen X3D"), "cpu2");

        // RAM
        Add("Corsair Vengeance 32GB DDR5", "6000MT/s CL30 dual kit.", 129m, 40, SeriesId("RAM", "Corsair", "Vengeance DDR5"), "ram");
        Add("Corsair Vengeance 16GB DDR5", "6000MT/s starter kit.", 69m, 45, SeriesId("RAM", "Corsair", "Vengeance DDR5"), "ram");
        Add("Corsair Dominator Titanium 32GB", "Flagship RGB Dominator.", 219m, 18, SeriesId("RAM", "Corsair", "Dominator Titanium"), "ram");
        Add("G.Skill Trident Z5 64GB", "6400MT/s RGB dual kit.", 249m, 22, SeriesId("RAM", "G.Skill", "Trident Z5"), "ram");
        Add("G.Skill Trident Z5 32GB", "6000MT/s RGB kit.", 139m, 28, SeriesId("RAM", "G.Skill", "Trident Z5"), "ram");
        Add("G.Skill Flare X5 32GB", "AMD Expo tuned kit.", 119m, 30, SeriesId("RAM", "G.Skill", "Flare X5"), "ram");
        Add("Kingston Fury Beast 32GB", "6000MT/s Beast kit.", 109m, 34, SeriesId("RAM", "Kingston", "Fury Beast"), "ram");
        Add("Kingston Fury Renegade 32GB", "6400MT/s Renegade kit.", 149m, 20, SeriesId("RAM", "Kingston", "Fury Renegade"), "ram");
        Add("Crucial Pro 32GB DDR5", "5600MT/s Pro kit.", 99m, 36, SeriesId("RAM", "Crucial", "Pro DDR5"), "ram");
        Add("TeamGroup T-Force Delta 32GB", "RGB Delta RGB kit.", 109m, 32, SeriesId("RAM", "TeamGroup", "T-Force Delta RGB"), "ram");

        // SSD
        Add("Samsung 990 Pro 2TB", "7000MB/s flagship NVMe.", 169m, 35, SeriesId("SSD", "Samsung", "990 PRO"), "ssd");
        Add("Samsung 990 Pro 1TB", "Flagship 1TB NVMe.", 99m, 40, SeriesId("SSD", "Samsung", "990 PRO"), "ssd");
        Add("Samsung 990 EVO 1TB", "Efficient everyday Gen4/5.", 89m, 38, SeriesId("SSD", "Samsung", "990 EVO"), "ssd");
        Add("WD Black SN850X 2TB", "Gaming SN850X 2TB.", 159m, 28, SeriesId("SSD", "WD", "Black SN850X"), "ssd");
        Add("WD Black SN850X 1TB", "Gaming SN850X 1TB.", 89m, 45, SeriesId("SSD", "WD", "Black SN850X"), "ssd");
        Add("WD Blue SN580 1TB", "Value Blue NVMe.", 69m, 42, SeriesId("SSD", "WD", "Blue SN580"), "ssd");
        Add("Crucial T700 2TB", "Gen5 Crucial flagship.", 219m, 16, SeriesId("SSD", "Crucial", "T700"), "ssd");
        Add("Crucial P3 Plus 2TB", "Value Gen4 2TB.", 109m, 30, SeriesId("SSD", "Crucial", "P3 Plus"), "ssd");
        Add("Kingston KC3000 2TB", "Fast KC3000 NVMe.", 149m, 22, SeriesId("SSD", "Kingston", "KC3000"), "ssd");
        Add("Kingston NV2 1TB", "Budget NV2 drive.", 59m, 50, SeriesId("SSD", "Kingston", "NV2"), "ssd");
        Add("Seagate FireCuda 530 2TB", "High-end FireCuda.", 179m, 14, SeriesId("SSD", "Seagate", "FireCuda 530"), "ssd");
        Add("Seagate FireCuda 520 1TB", "Solid FireCuda gaming.", 89m, 24, SeriesId("SSD", "Seagate", "FireCuda 520"), "ssd");

        // Motherboard
        Add("ASUS ROG Strix B650-A", "AM5 ATX, strong VRM, dual M.2.", 219m, 26, SeriesId("Motherboard", "ASUS", "ROG Strix"), "mb");
        Add("ASUS ROG Strix Z790-E", "Intel flagship ROG Strix.", 429m, 10, SeriesId("Motherboard", "ASUS", "ROG Strix"), "mb");
        Add("ASUS TUF B650-Plus WiFi", "Durable TUF AM5 board.", 189m, 22, SeriesId("Motherboard", "ASUS", "TUF Gaming"), "mb");
        Add("MSI MAG Z790 Tomahawk", "Wi-Fi 6E MAG Intel board.", 279m, 18, SeriesId("Motherboard", "MSI", "MAG"), "mb");
        Add("MSI MAG B650 Tomahawk", "AM5 MAG value board.", 199m, 20, SeriesId("Motherboard", "MSI", "MAG"), "mb");
        Add("MSI MPG B650 Edge WiFi", "MPG mid-high AM5.", 239m, 14, SeriesId("Motherboard", "MSI", "MPG"), "mb");
        Add("Gigabyte Aorus Elite B650", "Aorus Elite AM5.", 189m, 18, SeriesId("Motherboard", "Gigabyte", "Aorus Elite"), "mb");
        Add("Gigabyte Aorus Elite Z790", "Aorus Elite Intel.", 249m, 12, SeriesId("Motherboard", "Gigabyte", "Aorus Elite"), "mb");
        Add("Gigabyte B650 Gaming X", "Gaming X AM5.", 169m, 24, SeriesId("Motherboard", "Gigabyte", "Gaming X"), "mb");
        Add("ASRock B650 Steel Legend", "Steel Legend AM5.", 179m, 16, SeriesId("Motherboard", "ASRock", "Steel Legend"), "mb");
        Add("ASRock Z790 Phantom Gaming", "Phantom Gaming Intel.", 229m, 11, SeriesId("Motherboard", "ASRock", "Phantom Gaming"), "mb");

        // Power
        Add("Corsair RM1000x", "1000W Gold fully modular.", 189m, 30, SeriesId("Power", "Corsair", "RMx Series"), "psu");
        Add("Corsair RM850x", "850W Gold fully modular.", 149m, 28, SeriesId("Power", "Corsair", "RMx Series"), "psu");
        Add("Corsair HX1200i", "1200W Platinum digital.", 289m, 10, SeriesId("Power", "Corsair", "HXi Series"), "psu");
        Add("Seasonic Focus GX-750", "750W Gold Focus.", 129m, 34, SeriesId("Power", "Seasonic", "Focus GX"), "psu");
        Add("Seasonic Focus GX-850", "850W Gold Focus.", 149m, 26, SeriesId("Power", "Seasonic", "Focus GX"), "psu");
        Add("Seasonic Prime TX-1000", "1000W Titanium Prime.", 319m, 8, SeriesId("Power", "Seasonic", "Prime TX"), "psu");
        Add("be quiet! Straight Power 12 850W", "Near-silent Gold unit.", 169m, 18, SeriesId("Power", "be quiet!", "Straight Power"), "psu");
        Add("be quiet! Pure Power 12 M 750W", "Value modular Pure Power.", 109m, 28, SeriesId("Power", "be quiet!", "Pure Power"), "psu");
        Add("Cooler Master MWE Gold 850 V2", "850W MWE Gold.", 119m, 24, SeriesId("Power", "Cooler Master", "MWE Gold"), "psu");
        Add("Cooler Master V850 Platinum", "850W V Platinum.", 159m, 14, SeriesId("Power", "Cooler Master", "V Platinum"), "psu");
        Add("EVGA SuperNOVA 850 G6", "850W SuperNOVA Gold.", 139m, 16, SeriesId("Power", "EVGA", "SuperNOVA G6"), "psu");
        Add("EVGA SuperNOVA 1000 P2", "1000W SuperNOVA Platinum.", 229m, 9, SeriesId("Power", "EVGA", "SuperNOVA P2"), "psu");

        // Cooling
        Add("NZXT Kraken 360", "360mm AIO LCD-ready cooler.", 159m, 28, SeriesId("Cooling", "NZXT", "Kraken"), "cool");
        Add("NZXT Kraken 240", "240mm compact AIO.", 119m, 30, SeriesId("Cooling", "NZXT", "Kraken"), "cool");
        Add("NZXT T120 RGB", "Single-tower RGB air cooler.", 49m, 40, SeriesId("Cooling", "NZXT", "T120 RGB"), "cool");
        Add("Corsair iCUE Link H150i", "360mm iCUE Link AIO.", 189m, 16, SeriesId("Cooling", "Corsair", "iCUE Link H Series"), "cool");
        Add("Corsair A500", "Dual-tower Corsair air.", 89m, 22, SeriesId("Cooling", "Corsair", "A500"), "cool");
        Add("Noctua NH-D15", "Quiet dual-tower legend.", 109m, 36, SeriesId("Cooling", "Noctua", "NH-D15"), "cool");
        Add("Noctua NH-U12A", "Compact premium U-type.", 99m, 24, SeriesId("Cooling", "Noctua", "NH-U12A"), "cool");
        Add("be quiet! Dark Rock Pro 5", "Silent dual-tower.", 89m, 20, SeriesId("Cooling", "be quiet!", "Dark Rock Pro"), "cool");
        Add("be quiet! Pure Rock 2", "Value silent air cooler.", 39m, 42, SeriesId("Cooling", "be quiet!", "Pure Rock 2"), "cool");
        Add("Arctic Liquid Freezer III 360", "High-value 360 AIO.", 129m, 26, SeriesId("Cooling", "Arctic", "Liquid Freezer III"), "cool");
        Add("Arctic Freezer 34 eSports", "Budget tower cooler.", 29m, 48, SeriesId("Cooling", "Arctic", "Freezer 34 eSports"), "cool");
        Add("Cooler Master MasterLiquid 360L", "360mm MasterLiquid AIO.", 119m, 22, SeriesId("Cooling", "Cooler Master", "MasterLiquid"), "cool");
        Add("Cooler Master Hyper 212 Halo", "Classic Hyper 212 refresh.", 39m, 44, SeriesId("Cooling", "Cooler Master", "Hyper 212 Halo"), "cool");

        // Deactivate renamed legacy SKUs
        var legacyNames = new[]
        {
            "Apex R7 Gaming PC", "Shadow RTX Tower", "Forge X3 Prebuilt", "NovaBlade 16 Laptop", "PulseBook 15",
            "Vanguard 32GB DDR5", "Pulse 64GB DDR5", "NVMe 2TB Gen4", "NVMe 1TB Gen4",
            "Aorus B650 Board", "Z790 Gaming Board", "Vanguard 1000W PSU", "CoreShift 750W PSU",
            "FrostCore 360 AIO", "AirForge Dual Tower"
        };
        foreach (var product in await db.Products.Where(p => legacyNames.Contains(p.Name)).ToListAsync())
            product.IsActive = false;

        foreach (var item in catalog)
        {
            var existing = await db.Products.FirstOrDefaultAsync(p => p.Name == item.Name);
            if (existing is null)
            {
                db.Products.Add(new Product
                {
                    Name = item.Name,
                    Description = item.Description,
                    Price = item.Price,
                    Stock = item.Stock,
                    CategoryId = item.CategoryId,
                    ImageUrl = item.ImageUrl,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Description = item.Description;
                existing.Price = item.Price;
                existing.Stock = item.Stock;
                existing.CategoryId = item.CategoryId;
                existing.ImageUrl = item.ImageUrl;
                existing.IsActive = true;
            }
        }

        await db.SaveChangesAsync();
        await CatalogModelSeeder.EnsureEverySeriesHasModelsAsync(db);
    }

    public static string? GetCategoryImageUrl(string categoryName) =>
        categoryName.Trim().ToLowerInvariant() switch
        {
            "gaming pcs" => "https://images.unsplash.com/photo-1587202372775-e229f172b9d7?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "laptops" => "https://images.unsplash.com/photo-1603302576837-37561b2e2302?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "gpu" => "https://images.unsplash.com/photo-1591488320449-011701bb6704?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "cpu" => "https://images.unsplash.com/photo-1591799264318-7e6ef8ddb7ea?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "ram" => "https://images.unsplash.com/photo-1562976540-1502c2145186?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "ssd" => "https://images.unsplash.com/photo-1597872200969-2b65d196ce9a?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "motherboard" => "https://images.unsplash.com/photo-1518770660439-4636190af475?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "power" => "https://images.unsplash.com/photo-1555617981-dac3880eac6e?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            "cooling" => "https://images.unsplash.com/photo-1587202372634-32705e3bf49c?w=700&q=80&auto=format&fit=crop&ixlib=rb-4.0.3&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8ZW58MHx8fHx8fA%3D%3D",
            _ => null
        };
}
