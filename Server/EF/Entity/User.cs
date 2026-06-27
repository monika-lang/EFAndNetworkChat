using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Server.EF.Entity
{
	public class User
	{
		[JsonInclude]
		public Guid Id { get; set; }
		[JsonInclude]
		public string Username { get; set; }
		[JsonInclude]
		public string Password { get; set; }
		[JsonInclude]
		public string Email { get; set; }
		[JsonIgnore]
		public int UniqueCode { get
			{
				Random random = new Random();
				return random.Next(100000, 1000000);
			} }

		[JsonInclude]
		public int ChatColor { get; set; }
		[JsonInclude]
		public DateTime CreatedAt { get; set; }
		[JsonIgnore]
		public List<Chat>? chats { get; set; }
		[JsonIgnore]
		public List<ChatMessage>? ChatMessages { get; set; }
		[JsonIgnore]
		public List<ChatParticipant>? ChatParticipants { get; set; }
		[JsonIgnore]
        public List<UserChatReadStatus>? userChatReadStatuses { get; set; }
    }
}
