//using Microsoft.AspNet.Identity.EntityFramework;

using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace OrderProduct.Domain.Entities
{
  

    public class ApplicationUser : IdentityUser
    {
     
        [Required]
        public string Name { get; set; } = string.Empty; // avoid null warning
        [Required]
        public string? PhoneNumnber { get; set; }

        public string? StreetAddress { get; set; }
        public string? City { get; set; }
        public string? State { get; set; }
        public string? PostalCode { get; set; }
      
        public string? Role { get; set; }
        [JsonIgnore]
        public ICollection<Order> Orders { get; set; } = new HashSet<Order>();
    }
}
