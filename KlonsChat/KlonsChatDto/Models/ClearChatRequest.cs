using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsChatDto.Models
{
    /// <summary>
    /// Request to clear a user's chat.
    /// </summary>
    public class ClearChatRequest
    {
        public string UserGuid { get; set; }
    }
}
