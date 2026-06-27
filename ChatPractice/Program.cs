using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Scaffolding.Metadata;
using Microsoft.Extensions.Configuration;
using Server.EF;
using Server.EF.Entity;
using SMTPExample;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Server;
using Server.EF.Models;

namespace Client
{
	internal class Program
	{
		private ChatDbContext dbContext;
		static User? currentUser = null;
		static Chat? currentChat = null;
		static TcpClient client = new TcpClient("26.187.229.25", 5500);

		static readonly object consoleLock = new();
		static readonly StringBuilder currentInput = new();
		static User UserRegister()
		{
			Console.Clear();

			SendSystemMessage(MessageType.UsersRequest, null, null, null);
			byte[] user_bytes = new byte[8192];
			int bytesRead = client.GetStream().Read(user_bytes, 0, user_bytes.Length);

			var users = JsonSerializer.Deserialize<List<User>>(Encoding.UTF8.GetString(user_bytes, 0, bytesRead));
			Console.WriteLine("Enter the username of the new user: ");
			string? username = Console.ReadLine();
			while (string.IsNullOrEmpty(username) || users.Any(user => user.Username == username))
			{
				Console.Clear();
				Console.WriteLine("Username empty or is already used.");
				username = Console.ReadLine();
			}
			Console.Clear();
			Console.WriteLine("Enter the password of the new user: ");
			string? password = Console.ReadLine();
			while (string.IsNullOrEmpty(password))
			{
				Console.Clear();
				Console.WriteLine("Password empty.");
				password = Console.ReadLine();
			}
			Console.WriteLine("Enter the email: ");
			string? email = Console.ReadLine();
			while (string.IsNullOrEmpty(email))
			{
				Console.Clear();
				Console.WriteLine("Email empty.");
				email = Console.ReadLine();
			}
			Console.WriteLine(@"Select one of these colors for your chat: 
1. Dark Blue
2. Dark Green
3. Dark Cyan
4. Dark Red
5. Dark Magenta
6. Dark Yellow
7. Gray
8. Dark Gray
9. Blue
10. Green
11. Cyan
12. Red
13. Magenta
14. Yellow
15. White");
			int color = Convert.ToInt32(Console.ReadLine());

			User user = new User
			{
				Id = Guid.NewGuid(),
				Username = username,
				Email = email,
				Password = password,
				ChatColor = color,
				CreatedAt = DateTime.Now
			};
			SendSystemMessage(MessageType.UserSend, user, null, null);
			return user;
		}

		static User UserLogin()
		{
			User? user = null;
			bool user_done = false;
			SendSystemMessage(MessageType.UsersRequest, null, null, null);
			byte[] user_bytes = new byte[8192];
			int bytesRead = client.GetStream().Read(user_bytes, 0, user_bytes.Length);

			var users = JsonSerializer.Deserialize<List<User>>(Encoding.UTF8.GetString(user_bytes, 0, bytesRead));
			while (!user_done)
			{
				Console.Clear();
				Console.WriteLine("Enter the username: ");
				string? username = Console.ReadLine();
				var user_select = users.FirstOrDefault(x => x.Username == username);
				Console.WriteLine("Enter the password: ");
				string? password = Console.ReadLine();

				if (user_select is null) {
					Console.WriteLine("Wrong username or password");
					continue;
				}
				else if (password != user_select.Password)
				{
					Console.WriteLine("Wrong username or password");
					continue;
				}

				if (user_select is not null)
				{
					user = user_select;
					user_done = true;
				}
			}
			int mailnumber = user.UniqueCode;
			SendSystemMessage(MessageType.MailRequest, user, $"{mailnumber}", null);
			Console.WriteLine("AN EXTRA PASSWORD HAS BEEN SENT TO YOUR EMAIL.");
			Console.Write("PLEASE ENTER IT HERE: ");
			int code = Convert.ToInt32(Console.ReadLine());
			while (code != mailnumber)
			{
				Console.WriteLine("INCORRECT");
				Console.WriteLine("TRY AGAIN");
				Console.Write("ENTER THE CODE: ");
				code = Convert.ToInt32(Console.ReadLine());
			}
			return user;
		}
		static Chat ChatSelect()
		{
			SendSystemMessage(MessageType.ChatsRequest, currentUser, null, null);
			byte[] chat_bytes = new byte[8192];
			int bytesRead = client.GetStream().Read(chat_bytes, 0, chat_bytes.Length);

			var chats = JsonSerializer.Deserialize<List<MutablePair<Chat, int>>>(Encoding.UTF8.GetString(chat_bytes, 0, bytesRead));

			var global_chats = chats.Where(c => c.Key.IsGlobal).ToList();
			var private_chats = chats.Where(c => !c.Key.IsGlobal).ToList();

			Console.WriteLine("1. Global Chats\n2. Private chats");
			int selection = Convert.ToInt32(Console.ReadLine());
			Console.Clear();
			if (selection == 1)
			{
				int count = 1;
				foreach(var chatNotificationPair in global_chats)
				{
					Console.WriteLine($"{count}.{chatNotificationPair.Key.Name}; {chatNotificationPair.Value} unread messages");
					count++;
				}
			}
			else if (selection == 2)
			{
				int count = 1;
				foreach (var chatNotificationPair in private_chats)
				{
					Console.WriteLine($"{count}.{chatNotificationPair.Key.Name}; {chatNotificationPair.Value} unread messages");
					count++;
				}
			}

			Console.WriteLine("Choose one of the chats to join in: ");
			int chat_select = Convert.ToInt32(Console.ReadLine()) - 1;
			if (selection == 1)
			{
				return global_chats[chat_select].Key;
			}
			else
			{
				return private_chats[chat_select].Key;
			}
		}
		static void CreateChat()
		{
			SendSystemMessage(MessageType.UsersRequest, currentUser, null, null);
			byte[] user_bytes = new byte[8192];
			int bytesRead = client.GetStream().Read(user_bytes, 0, user_bytes.Length);

			var users = JsonSerializer.Deserialize<List<User>>(Encoding.UTF8.GetString(user_bytes, 0, bytesRead));
            Console.WriteLine("Enter the new chat name: ");
			string? chat_name = Console.ReadLine();
			while (string.IsNullOrEmpty(chat_name))
			{
				Console.WriteLine("The chat must have a name.");
				chat_name = Console.ReadLine();
			}
			Guid chatId = Guid.NewGuid();
			List<ChatParticipant> pariticipants = new List<ChatParticipant>{
				new ChatParticipant{
					Id = Guid.NewGuid(),
					ChatId = chatId,
					UserId = currentUser.Id,
					IsAdmin = true
				}
			};

			bool global = true;
			Console.WriteLine(@"
Will the chat be global?
1. Yes
2. No");
			
			int global_select = Convert.ToInt32(Console.ReadLine());
			Console.Clear();
			if (global_select == 1)
			{
				global = true;
				foreach (var user in users)
				{
					pariticipants.Add(
						new ChatParticipant
						{
							Id = Guid.NewGuid(),
							ChatId = chatId,
							UserId = user.Id,
							IsAdmin = false
						}
					);

				}

			}
			else if (global_select == 2)
			{
				global = false;

				while (true)
				{
					if (users.Count == 0)
					{
						global = true;
						break;
					}
					for (int i = 0; i < users.Count; i++)
					{
						Console.WriteLine("{0}. {1}", i + 1, users[i].Username);
					}
					Console.WriteLine("Enter the user you want to include (enter 0 to stop): ");
					int user_select = Convert.ToInt32(Console.ReadLine()) - 1;
					if (user_select == -1)
					{
						break;
					}
					else
					{
						pariticipants.Add(
							new ChatParticipant
							{
								Id = Guid.NewGuid(),
								ChatId = chatId,
								UserId = users[user_select].Id,
								IsAdmin = false
							}
						);
						users = users.Where(u => u.Id != users[user_select].Id).ToList();
					}
				}
			}
			Chat chat = new Chat
			{
				Id = chatId,
				UserId = currentUser.Id,
				Name = chat_name,
				IsGlobal = global,
				ChatParticipants = pariticipants,
				CreatedAt = DateTime.Now
			};
			SendSystemMessage(MessageType.ChatSend, null, null, chat);
            Console.WriteLine("All users added so chat was made global.");
            Console.WriteLine("Chat created. Select it in chat select.");
			Console.ReadKey();
		}

		static void BroadcastChat()
		{
			bool running = true;
			while (running)
			{
				while (currentUser is null)
				{
					Console.WriteLine(@"

░█████╗░██╗░░██╗░█████╗░████████╗
██╔══██╗██║░░██║██╔══██╗╚══██╔══╝
██║░░╚═╝███████║███████║░░░██║░░░
██║░░██╗██╔══██║██╔══██║░░░██║░░░
╚█████╔╝██║░░██║██║░░██║░░░██║░░░
░╚════╝░╚═╝░░╚═╝╚═╝░░╚═╝░░░╚═╝░░░

1. REGISTER USER
2. LOGIN
3. EXIT APP
");
					int user_select = Convert.ToInt32(Console.ReadLine());
					switch (user_select)
					{
						case 1:
							currentUser = UserRegister();
							break;
						case 2:
							currentUser = UserLogin();
							break;
						case 3:
							running = false;
							break;
						default:
							Console.WriteLine("Try again!");
							break;
					}
					Console.Clear();
					if (!running) break;
				}

				while (currentUser is not null)
				{
					Console.WriteLine(@"
1. Select Chat
2. Create Chat
3. Log out
4. Exit app");
					int menu_select = Convert.ToInt32(Console.ReadLine());
                    Console.Clear();
                    switch (menu_select)
					{
						case 1:
							currentChat = ChatSelect();
							break;
						case 2:
							CreateChat();
							break;
						case 3:
							currentUser = null;
							break;
						case 4:
							running = false;
							break;
						default:
							Console.WriteLine("Enter a valid selection.");
							break;
					}
                    Console.Clear();
                    if (currentChat is not null || currentUser is null || !running)
					{
						break;
					}
					
				}

				while (currentChat is not null)
				{
					Console.WriteLine($"Hello, {currentUser.Username}. You can start typing.");

					CancellationTokenSource cts = new CancellationTokenSource();
					Task.Run(async () =>
					{
						await RecieveMessagesAsync(client, cts.Token);
					});
					Console.WriteLine($"REMEMBER ESC TO EXIT CURRENT CHAT USER {currentUser.Username.ToUpper()} :]");
                    SendSystemMessage(MessageType.HistoryRequest, currentUser, null, currentChat);
                    SendSystemMessage(MessageType.JoinChat, currentUser, null, currentChat);
                    while (true)
					{
						ConsoleKeyInfo key =
		Console.ReadKey(intercept: true);

						lock (consoleLock)
						{
							if (key.Key == ConsoleKey.Escape)
							{
								cts.Cancel();
								SendSystemMessage(MessageType.LeaveChat, currentUser, null, currentChat);
								Console.Clear();
								currentChat = null;
								currentInput.Clear();
								break;
							}

							if (key.Key == ConsoleKey.Backspace)
							{
								if (currentInput.Length > 0)
								{
									currentInput.Length--;

									Console.Write("\r");
									Console.Write(
										new string(' ', Console.WindowWidth - 1));
									Console.Write("\r");

									DrawInputLine();
								}

								continue;
							}

							if (key.Key == ConsoleKey.Enter)
							{
								string message = currentInput.ToString();

                                Console.Write("\r");
                                Console.Write(new string(' ', Console.WindowWidth - 1));
                                Console.Write("\r");

                                currentInput.Clear();

								Console.WriteLine();

								if (!string.IsNullOrWhiteSpace(message))
								{
									SendChatMesage(
										currentUser,
										currentChat,
										message);
								}

								DrawInputLine();
								continue;
							}

							currentInput.Append(key.KeyChar);
							Console.Write(key.KeyChar);
						}
					}
				}
			}
		}

		static void SendChatMesage(User user, Chat chat, string message)
		{
			var msg = new ChatMessage { MessageType = MessageType.Chat, Chat = chat, Message = message, User = user, Id = Guid.NewGuid(), Timestamp = DateTime.Now };
			SendMessage(msg);
		}

		static void SendSystemMessage(MessageType type, User? user, string? text, Chat? chat)
		{
			var msg = new ChatMessage { MessageType = type, User = user, Message = text is null ? string.Empty : text, Chat = chat, Id = Guid.NewGuid(), Timestamp = DateTime.Now};
			SendMessage(msg);
		}

		static void SendMessage(ChatMessage msg)
		{
			byte[] data = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(msg));
			client.GetStream().Write(data, 0, data.Length);
		}

		static void DrawInputLine()
		{
			Console.Write("\r");
			Console.Write("> ");
			Console.Write(currentInput.ToString());
		}

		static void PrintChatMessage(MessageType type, string username, string message, ConsoleColor color)
		{
			lock (consoleLock)
			{
				Console.Write("\r");
				Console.Write(new string(' ', Console.WindowWidth - 1));
				Console.Write("\r");
				if (type == MessageType.JoinChat)
				{
					Console.WriteLine($"{username} has joined the chat");
				}
				else if (type == MessageType.LeaveChat) {
					Console.WriteLine($"{username} has joined the chat");
				}
				else
				{
					Console.ForegroundColor = color;
					Console.WriteLine($"{username}: {message}");
				}
				Console.ResetColor();
				DrawInputLine();
			}
		}
		static void PrintSystemMessage(string message)
		{
			lock (consoleLock)
			{
				Console.Write("\r");
				Console.Write(new string(' ', Console.WindowWidth - 1));
				Console.Write("\r");
				Console.WriteLine(message);
				DrawInputLine();
			}
		}

		static async Task RecieveMessagesAsync(TcpClient tcpClient, CancellationToken ct)
		{
			try
			{
				while (true)
				{
					byte[] buffer = new byte[4096*2];
					int bytesRead = await tcpClient.GetStream().ReadAsync(buffer, 0, buffer.Length, ct);
					if (bytesRead == 0)
					{
						Console.WriteLine("SERVER DISCONNECT. TRY TO USE CHAT AGAIN LATER :)");
						break;
					}
					var msg = JsonSerializer.Deserialize<ChatMessageModel>(Encoding.UTF8.GetString(buffer, 0, bytesRead));
					if (msg == null) continue;
					switch (msg.MessageType)
					{
						case MessageType.Chat:
							PrintChatMessage(msg.MessageType, msg.Username, msg.Message, msg.ChatColor);
							break;
						case MessageType.HistoryResponse:
							var messages = JsonSerializer.Deserialize<List<ChatMessageModel>>(msg.Message);
							foreach (var messageItem in messages)
							{
								PrintChatMessage(messageItem.MessageType,messageItem.Username, messageItem.Message, messageItem.ChatColor);
							}
							break;
						case MessageType.JoinChat:
							PrintSystemMessage($"{msg.Username} has joined the chat");
							break;
						case MessageType.LeaveChat:
							PrintSystemMessage($"{msg.Username} has left the chat");
							break;
					}
				}
			}
			catch (OperationCanceledException e)
			{
				return;
			}
			catch (Exception ex)
			{
				Console.WriteLine("Recieve error: {0}", ex.Message);
				Console.ReadKey();
			}
		}

		static void Main(string[] args)
		{
			BroadcastChat();
			client.Close();
			client.Dispose();
			Console.WriteLine("Thanks for using this chat app.");
			Console.WriteLine("Press any key to continue\n");
			Console.ReadKey();
		}
	}
}
