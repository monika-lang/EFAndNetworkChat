using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Server.EF.Entity
{
    public enum MessageType
    {
        Chat,
        HistoryRequest,
        HistoryResponse,
        UsersRequest,
        ChatsRequest,
        UserSend,
        ChatSend,     
        JoinChat,           
        LeaveChat,
        MailRequest
    }
    public class ChatMessage
    {
        [JsonInclude]
        public Guid Id { get; set; }

        [JsonIgnore]
        public Guid UserId { get; set; }

        [JsonIgnore]
        public Guid ChatId { get; set; }
        
        [JsonInclude]
        public string Message { get; set; }
        [JsonInclude]
        public MessageType MessageType { get; set; }
        [JsonInclude]
        public DateTime Timestamp { get; set; }
        [JsonInclude]
        public User? User { get; set; }
        [JsonInclude]
        public Chat? Chat { get; set; }
    }
}
