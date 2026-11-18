

using WordSoul.Domain.Enums;

namespace WordSoul.Domain.Entities
{
    public class Item
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty ;
        public string? ImageUrl { get; set; }
        public ItemType Type { get; set; }
        public DateTime CreatedDate { get; set;} = DateTime.UtcNow;

        public List<UserItem> UserItems { get; set; } = [];
    }

    
}
