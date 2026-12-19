using System.Collections.Generic;

namespace KlonsChatDto.Models
{
    public enum EGetItemsResult { None, Ok, UserNotFound, Error }
    /// <summary>
    /// Result of /items: status and the messages.
    /// </summary>
    public class GetItemsResult
    {
        public EGetItemsResult Result { get; set; } = EGetItemsResult.None;
        public List<ItemDto> Items { get; set; }
    }
}