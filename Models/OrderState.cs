using System;
using System.Collections.Generic;

namespace StroyMagazin.Models;

public partial class OrderState
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();
}
