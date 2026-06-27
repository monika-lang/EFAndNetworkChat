using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Server.EF.Entity
{
    public class ChatParticipant
    {
        public Guid Id { get; set; }
        public Guid ChatId { get; set; }
        public Guid UserId { get; set; }
        public bool IsAdmin { get; set; }

        [JsonIgnore]
        public Chat? Chat { get; set; }
        [JsonIgnore]
        public User? User { get; set; }
        
    }
}
