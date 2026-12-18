using KlonsChatDto.Models;
using Refit;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsF.ClassesChat
{
    /// <summary>
    /// REST interface of the KlonsChat API server (send, update, clear chat).
    /// </summary>
    public interface IChatApi
    {
        [Post("/item")]
        Task<ApiResponse<AddItemsResult>> AddItem([Body] AddItemRequest req);

        [Get("/items/{userguid}/{lastid}")]
        Task<ApiResponse<GetItemsResult>> GetItems(string userguid, int lastid);

        [Get("/clearchat/{userguid}")]
        Task<ApiResponse<ClearChatResponse>> ClearChat(string userguid);
    }

}
