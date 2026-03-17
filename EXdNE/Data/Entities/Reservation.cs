using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EXdNE.Data.Entities
{
    public class Reservation
    {
        public Guid Id { get; set; }
        public Guid BookId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime ReservationDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public bool IsPickedUp { get; set; }
        public Guid? UserId { get; set; }
    }
}
