using System;
using System.Collections.Generic;

namespace StroyMagazin.Models;

public partial class Order
{
    public long Id { get; set; }

    public DateOnly OrderDate { get; set; }

    public DateOnly DeliveryDate { get; set; }

    public long Adress { get; set; }

    public long UserId { get; set; }

    public int CodeForObtaining { get; set; }

    public long OrderState { get; set; }

    public virtual Address AdressNavigation { get; set; } = null!;

    public virtual ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

    public virtual OrderState OrderStateNavigation { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
