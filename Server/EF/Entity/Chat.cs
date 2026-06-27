using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Server.EF.Entity
{
    public class Chat
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; } // Id of the creator of the chat.
        public string Name { get; set; }
        public bool IsGlobal { get; set; }
        public DateTime CreatedAt { get; set; }

        [JsonIgnore]
        public User? User { get; set; }
        
        [JsonIgnore]
        public List<ChatMessage>? ChatMessages { get; set; }

        [JsonInclude]
        public List<ChatParticipant>? ChatParticipants { get; set; }

        [JsonIgnore]
        public List<UserChatReadStatus>? userChatReadStatuses { get; set; }
    }
}
