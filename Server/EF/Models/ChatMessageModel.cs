using Server.EF.Entity;
using System;
using System.Collections.Generic;
using System.Text;

namespace Server.EF.Models
{
    public class ChatMessageModel
    {
        public MessageType MessageType { get; set; }
        public string Username { get; set; }
        public string? Message { get; set; }
        public ConsoleColor ChatColor { get; set; }
    }
}
