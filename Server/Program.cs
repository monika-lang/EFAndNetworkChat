using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualBasic;
using Server.EF;
using Server.EF.Entity;
using Server.EF.Models;
using SMTPExample;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Server
{
	internal class Program
	{
		static Dictionary<TcpClient, MutablePair<bool, Guid?>> clients = new();
		static ChatDbContext _context = new();
		static async Task SendUsers(TcpClient client, User? user)
		{
			List<User> users = new();
			if (user is null) users = _context.Users.ToList();
			else users = _context.Users.Where(u => u.Id != user.Id).ToList();
			var json = JsonSerializer.Serialize(users);
			var array = Encoding.UTF8.GetBytes(json);
			client.GetStream().Write(array, 0, array.Length);
		}
		static async Task SendChats(TcpClient client, User user) { 
			var chats = _context.Chats.Where(ch => ch.ChatParticipants.Any(ChatP => ChatP.UserId == user.Id)).ToList();
			var statuses = _context.UserChatReadStatuses.Where(UCRS => UCRS.UserId == user.Id).OrderBy(UCRS => UCRS.LastReadTime).ToList();
			var counts = new List<int>();
			foreach(var status in statuses)
			{
				var chatMessages = _context.ChatMessages.Where(cm => cm.Timestamp > status.LastReadTime && cm.ChatId == status.ChatId).ToList();
				var ordered_messages = chatMessages.OrderBy(cm => cm.Timestamp).ToList();
				var lastHundred = ordered_messages.TakeLast(100).ToList();
				counts.Add(lastHundred.Count());
			}
			List<MutablePair<Chat, int>> chatsAndNotifs = new();
			for (int i = 0; i < chats.Count; i++) {
				chatsAndNotifs.Add(new MutablePair<Chat, int>(chats[i], counts[i]));
			}
			string json = JsonSerializer.Serialize(chatsAndNotifs);
			var array = Encoding.UTF8.GetBytes(json);
			await client.GetStream().WriteAsync(array, 0, array.Length);
			Console.WriteLine("Message sent");
		}
		static async Task SendHistory(TcpClient client, Chat chat) {
			try
			{
				var messages = _context.ChatMessages.Include(cm => cm.User);
				var specific_messages = messages.Where(cm => cm.ChatId == chat.Id).ToList();
				var ordered_messages = specific_messages.OrderBy(cm => cm.Timestamp).ToList();
				List<ChatMessage> lastHundred = ordered_messages.TakeLast(100).ToList();
				List<ChatMessageModel> models = lastHundred.Select(cm => new ChatMessageModel { 
					ChatColor = (ConsoleColor)cm.User.ChatColor,
					Username = cm.User.Username,
					Message = cm.Message,
					MessageType = cm.MessageType
				}).ToList();
				ChatMessageModel history = new ChatMessageModel();
				history.MessageType = MessageType.HistoryResponse;
				history.Message = JsonSerializer.Serialize(models);
				string SerializedHistory = JsonSerializer.Serialize(history);
				byte[] ByteHistory = Encoding.UTF8.GetBytes(SerializedHistory);
				await client.GetStream().WriteAsync(ByteHistory, 0, ByteHistory.Length);
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}
		}
		static async Task Broadcast(ChatMessage msg)
		{
			try
			{
				ChatMessage fixedMessage = new ChatMessage
				{
					Id = msg.Id,
					Message = msg.Message,
					ChatId = msg.Chat.Id,
					UserId = msg.User.Id,
					MessageType = msg.MessageType,
					Timestamp = msg.Timestamp
				};
				ChatMessageModel model = new ChatMessageModel
				{
					Username = msg.User.Username,
					Message = msg.Message,
					MessageType = msg.MessageType,
					ChatColor = (ConsoleColor)msg.User.ChatColor
				};

				_context.ChatMessages.Add(fixedMessage);
				_context.SaveChanges();
				foreach (var client in clients)
				{
					try
					{
						if (client.Value.Key && fixedMessage.ChatId == client.Value.Value)
						{
							var chatMessageArray = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(model));
							await client.Key.GetStream().WriteAsync(chatMessageArray, 0, chatMessageArray.Length);
						}
					}
					catch
					{
						continue;
					}
				}
			}
			catch (Exception e)
			{
				Console.WriteLine(e.Message);
			}
		}
		static async Task UserRecieve(User user)
		{
			var statuses = new List<UserChatReadStatus>();
			var pariticipate = new List<ChatParticipant>();
			var chats = _context.Chats.ToList();
			foreach (var chat in chats) {
				statuses.Add(new UserChatReadStatus
				{
					Id = Guid.NewGuid(),
					UserId = user.Id,
					ChatId = chat.Id,
					LastReadTime = user.CreatedAt
				});
				if (chat.IsGlobal)
				{
					pariticipate.Add(new ChatParticipant { 
						Id = Guid.NewGuid(),
						ChatId = chat.Id,
						UserId = user.Id,
						IsAdmin = false
					});
				}
			}
			await _context.Users.AddAsync(user);
			await _context.UserChatReadStatuses.AddRangeAsync(statuses);
			await _context.ChatParticipants.AddRangeAsync(pariticipate);
			_context.SaveChanges();
		}
		static async Task ChatRecieve(Chat chat)
		{
			var statuses = new List<UserChatReadStatus>();
			var users = _context.Users.ToList();

			foreach(var user in users)
			{
				statuses.Add(new UserChatReadStatus
				{
					Id = Guid.NewGuid(),
					UserId = user.Id,
					ChatId = chat.Id,
					LastReadTime = chat.CreatedAt
				});
			}
			await _context.Chats.AddAsync(chat);
			await _context.UserChatReadStatuses.AddRangeAsync(statuses);
			await _context.ChatParticipants.AddRangeAsync(chat.ChatParticipants);
			_context.SaveChanges();
		}
		static async Task UserReadStatusUpdate(ChatMessage msg, User user, Chat chat)
		{
			var status = _context.UserChatReadStatuses.FirstOrDefault(UCRS => UCRS.UserId == user.Id && UCRS.ChatId == chat.Id);
			status.LastReadTime = DateTime.Now;
			_context.UserChatReadStatuses.Update(status);
			_context.SaveChanges();
		}
		static async Task MailSend(ChatMessage msg, User user)
		{
			var config = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json", false, reloadOnChange: true).Build();

			var smtpConfig = config.GetSection("Smtp:Gmail").Get<SmtpConfig>()!;
			var mailSender = new MailSender(smtpConfig);
			await mailSender.SendEmail(user.Email, msg.Message);
		 
		}
		static async Task HandleClient(TcpClient client)
		{
			try
			{
				NetworkStream stream = client.GetStream();

				while (true)
				{
					byte[] buffer = new byte[8192];

					int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);

					if (bytesRead == 0)
					{
						Console.WriteLine("CLIENT DISCONNECT");
						break;
					}

					string json = Encoding.UTF8.GetString(buffer, 0, bytesRead);

					ChatMessage? message =
						JsonSerializer.Deserialize<ChatMessage>(json);

					if (message == null)
						continue;

					switch (message.MessageType)
					{
						case MessageType.UsersRequest:
							await SendUsers(client, message.User);
							break;
						case MessageType.ChatsRequest:
							await SendChats(client, message.User);
							break;
						case MessageType.HistoryRequest:
							await SendHistory(client, message.Chat);
							break;
						case MessageType.Chat:
							await Broadcast(message);
							break;
						case MessageType.UserSend:
							await UserRecieve(message.User);
							break;
						case MessageType.ChatSend:
							ChatRecieve(message.Chat);
							break;
						case MessageType.JoinChat:
							clients[client].Key = true;
							clients[client].Value = message.Chat.Id;
							await Broadcast(message);
							break;
						case MessageType.LeaveChat:
							await UserReadStatusUpdate(message, message.User, message.Chat);
							clients[client].Key = false;
							clients[client].Value = null;
							await Broadcast(message);
							break;
						case MessageType.MailRequest:
							await MailSend(message, message.User);
							break;
					}
				}
			}
			finally
			{
				lock (clients)
				{
					clients.Remove(client);
				}

				client.Close();
			}
		}
		static void Main(string[] args)
		{
			IPAddress ip = IPAddress.Parse("26.187.229.25");
			TcpListener listener = new(ip, 5500);
			listener.Start();
			Console.WriteLine("SERVER START");
			
			while (true)
			{
				TcpClient client = listener.AcceptTcpClient();
				
				lock(clients)
				{
					clients.Add(client, new MutablePair<bool, Guid?>(false, null)); 
				}
				Task.Run(async () => await HandleClient(client));
			}
		}
	}
}
