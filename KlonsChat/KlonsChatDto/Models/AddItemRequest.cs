namespace KlonsChatDto.Models
{
    /// <summary>
    /// Request of /item: user GUID, support GUID (only for answers), text.
    /// </summary>
    public class AddItemRequest
    {
        public string UserGuid { get; set; }
        public string SupportGuid { get; set; }
        public string Content { get; set; }
    }
}