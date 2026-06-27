using Server.EF.Entity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Server.EF
{
	public class ChatDbContext :DbContext
	{
		public DbSet<Chat> Chats { get; set; }
		public DbSet<ChatMessage> ChatMessages { get; set; }
		public DbSet<ChatParticipant> ChatParticipants { get; set; }
		public DbSet<User> Users { get; set; }
		public DbSet<UserChatReadStatus> UserChatReadStatuses { get; set; }

		protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
		{
			optionsBuilder.UseSqlServer(
				@"Data Source=(LocalDB)\MSSQLLocalDB;
				Initial Catalog=ChatApplication;
				Integrated Security=True");
		}
		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			modelBuilder.Entity<User>().HasData(
				new User
				{
					Id = Guid.Parse("2A7C8534-D9BE-424A-AFF4-DA7A6262FB16"),
					Username = "VO1D",
					Password = "AdministratorPassword241",
					Email = "monikafan567@gmail.com",
					ChatColor = (int)ConsoleColor.Magenta,
					CreatedAt = new DateTime(639178133070000000, DateTimeKind.Local)
				});
			modelBuilder.Entity<Chat>().HasData(
				new Chat
				{
					Id = Guid.Parse("B10703C8-84AC-4DE7-B4F4-DEB1F176C568"),
					UserId = Guid.Parse("2A7C8534-D9BE-424A-AFF4-DA7A6262FB16"),
					Name = "Global Chat",
					IsGlobal = true,
					CreatedAt = new DateTime(639178133070000000, DateTimeKind.Local)
				});
			modelBuilder.Entity<ChatParticipant>().HasData(new ChatParticipant
			{
				Id = Guid.Parse("5707D7E0-0C7A-439B-966F-4841DC6AC19B"),
				UserId = Guid.Parse("2A7C8534-D9BE-424A-AFF4-DA7A6262FB16"),
				ChatId = Guid.Parse("B10703C8-84AC-4DE7-B4F4-DEB1F176C568"),
				IsAdmin = false
			});
			modelBuilder.Entity<UserChatReadStatus>().HasData(
					new UserChatReadStatus
					{
						Id = Guid.Parse("A9707E47-F64A-4920-B25C-710C013E4B0F"),
						UserId = Guid.Parse("2A7C8534-D9BE-424A-AFF4-DA7A6262FB16"),
						ChatId = Guid.Parse("B10703C8-84AC-4DE7-B4F4-DEB1F176C568"),
						LastReadTime = new DateTime(639178133070000000, DateTimeKind.Local)
					}
				);
			modelBuilder.Entity<ChatMessage>()
				.HasOne(cm => cm.User)
				.WithMany(u => u.ChatMessages)
				.HasForeignKey(cm => cm.UserId)
				.HasPrincipalKey(u => u.Id)
				.OnDelete(DeleteBehavior.Restrict);
			modelBuilder.Entity<ChatMessage>()
				.HasOne(cm => cm.Chat)
				.WithMany(c => c.ChatMessages)
				.HasForeignKey(cm => cm.ChatId)
				.HasPrincipalKey(c => c.Id)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<ChatParticipant>()
				.HasOne(ChatP => ChatP.User)
				.WithMany(u => u.ChatParticipants)
				.HasForeignKey(ChatP => ChatP.UserId)
				.HasPrincipalKey(u => u.Id)
				.OnDelete(DeleteBehavior.Restrict);
			modelBuilder.Entity<ChatParticipant>()
				.HasOne(ChatP => ChatP.Chat)
				.WithMany(c => c.ChatParticipants)
				.HasForeignKey(ChatP => ChatP.ChatId)
				.HasPrincipalKey(c => c.Id)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<Chat>()
				.HasOne(ch => ch.User)
				.WithMany(u => u.chats)
				.HasForeignKey(ch => ch.UserId)
				.HasPrincipalKey(u => u.Id)
				.OnDelete(DeleteBehavior.Cascade);

			modelBuilder.Entity<UserChatReadStatus>()
				.HasOne(UCRS => UCRS.Chat)
				.WithMany(ch => ch.userChatReadStatuses)
				.HasForeignKey(UCRS => UCRS.ChatId)
				.HasPrincipalKey(ch => ch.Id)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<UserChatReadStatus>()
				.HasOne(UCRS => UCRS.User)
				.WithMany(u => u.userChatReadStatuses)
				.HasForeignKey(UCRS => UCRS.UserId)
				.HasPrincipalKey(u => u.Id)
				.OnDelete(DeleteBehavior.Restrict);
		}
	}
}
