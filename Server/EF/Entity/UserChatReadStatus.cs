using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using System.Text.Json.Serialization;

namespace Server.EF.Entity
{
    public class UserChatReadStatus
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public Guid ChatId { get; set; }
        public DateTime LastReadTime { get; set; }

        [JsonIgnore]
        public User? User { get; set; }

        [JsonIgnore]
        public Chat? Chat { get; set; }
    }
}
