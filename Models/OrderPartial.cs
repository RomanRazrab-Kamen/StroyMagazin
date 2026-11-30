using System.Linq;

namespace StroyMagazin.Models
{
    public partial class Order
    {
        public string DisplayArtikul
        {
            get
            {
                if (OrderItems != null && OrderItems.Any())
                {
                    return string.Join(", ", OrderItems.Select(oi => oi.ProductId));
                }

                return Id.ToString();
            }
        }
    }
}