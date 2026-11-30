using System;
using System.Collections.Generic;

namespace StroyMagazin.Models;

public partial class Product
{
    public string Artikul { get; set; } = null!;

    public string Name { get; set; } = null!;

    public long Unit { get; set; }

    public decimal Price { get; set; }

    public long Supplier { get; set; }

    public long Manufacturer { get; set; }

    public long Category { get; set; }

    public int? Sale { get; set; }

    public int AvaibleQuantity { get; set; }

    public string? Description { get; set; }

    public string? Image { get; set; }

    public virtual Category CategoryNavigation { get; set; } = null!;

    public virtual Publisher ManufacturerNavigation { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual Author SupplierNavigation { get; set; } = null!;

    public virtual Unit UnitNavigation { get; set; } = null!;
}
