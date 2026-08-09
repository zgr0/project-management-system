using Microsoft.EntityFrameworkCore;
using project_management_system.Models;

namespace project_management_system.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            // Full seed only on empty DB
            bool needsFullSeed = !await db.Users.AnyAsync(u => u.Email == "admin@demo.com");

            var now = DateTime.UtcNow;

            if (!needsFullSeed)
            {
                // Still ensure viewer demo account exists (idempotent)
                if (!await db.Users.AnyAsync(u => u.Email == "viewer@demo.com"))
                {
                    db.Users.Add(new UserModel
                    {
                        FirstName = "Viewer", LastName = "User",
                        Email = "viewer@demo.com",
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                        Role = RoleEnum.Viewer, Department = "Misafir",
                        CreatedAt = now, IsActive = true
                    });
                    await db.SaveChangesAsync();
                }
                return;
            }

            // --- Users ---
            var users = new List<UserModel>
            {
                new() {
                    FirstName = "Admin", LastName = "User",
                    Email = "admin@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.Admin, Department = "Yönetim",
                    CreatedAt = now.AddDays(-150), IsActive = true
                },
                new() {
                    FirstName = "Ahmet", LastName = "Yılmaz",
                    Email = "ahmet@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.ProjectManager, Department = "Yönetim",
                    CreatedAt = now.AddDays(-120), IsActive = true
                },
                new() {
                    FirstName = "Zeynep", LastName = "Kaya",
                    Email = "zeynep@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.ProjectManager, Department = "Ürün",
                    CreatedAt = now.AddDays(-100), IsActive = true
                },
                new() {
                    FirstName = "Burak", LastName = "Demir",
                    Email = "burak@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.TeamMember, Department = "Yazılım",
                    CreatedAt = now.AddDays(-90), IsActive = true
                },
                new() {
                    FirstName = "Selin", LastName = "Çelik",
                    Email = "selin@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.TeamMember, Department = "Yazılım",
                    CreatedAt = now.AddDays(-80), IsActive = true
                },
                new() {
                    FirstName = "Murat", LastName = "Arslan",
                    Email = "murat@demo.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                    Role = RoleEnum.TeamMember, Department = "Tasarım",
                    CreatedAt = now.AddDays(-70), IsActive = true
                },
            };

            db.Users.AddRange(users);
            await db.SaveChangesAsync();

            var admin = users[0];
            var ahmet = users[1];
            var zeynep = users[2];
            var burak = users[3];
            var selin = users[4];
            var murat = users[5];

            // Viewer added after the core 6 so their ids (1-6) stay stable
            var viewer = new UserModel
            {
                FirstName = "Viewer", LastName = "User",
                Email = "viewer@demo.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Demo1234"),
                Role = RoleEnum.Viewer, Department = "Misafir",
                CreatedAt = now, IsActive = true
            };
            db.Users.Add(viewer);
            await db.SaveChangesAsync();

            // --- Projects ---
            var projects = new List<ProjectModel>
            {
                new() {
                    Name = "E-Ticaret Platformu",
                    Description = "Şirketin yeni online satış platformu geliştirme projesi.",
                    StartDate = now.AddDays(-60),
                    EndDate = now.AddDays(30),
                    Status = ProjectStatus.Active,
                    OwnerId = zeynep.Id,
                    CreatedAt = now.AddDays(-60)
                },
                new() {
                    Name = "Mobil Uygulama Yeniden Tasarımı",
                    Description = "iOS ve Android uygulamalarının UI/UX yenilenmesi.",
                    StartDate = now.AddDays(-20),
                    EndDate = now.AddDays(60),
                    Status = ProjectStatus.Planning,
                    OwnerId = ahmet.Id,
                    CreatedAt = now.AddDays(-20)
                },
                new() {
                    Name = "Veri Analitik Panosu",
                    Description = "Yönetim için gerçek zamanlı iş zekası dashboard.",
                    StartDate = now.AddDays(-90),
                    EndDate = now.AddDays(-5),
                    Status = ProjectStatus.Completed,
                    OwnerId = ahmet.Id,
                    CreatedAt = now.AddDays(-90)
                },
            };

            db.Projects.AddRange(projects);
            await db.SaveChangesAsync();

            var p1 = projects[0];
            var p2 = projects[1];
            var p3 = projects[2];

            // --- Project Members ---
            var members = new List<ProjectMemberModel>
            {
                // P1
                new() { ProjectId = p1.Id, UserId = zeynep.Id, Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-60), IsActive = true },
                new() { ProjectId = p1.Id, UserId = burak.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-58), IsActive = true },
                new() { ProjectId = p1.Id, UserId = selin.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-55), IsActive = true },
                new() { ProjectId = p1.Id, UserId = murat.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-50), IsActive = true },
                // P2
                new() { ProjectId = p2.Id, UserId = ahmet.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-20), IsActive = true },
                new() { ProjectId = p2.Id, UserId = murat.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-18), IsActive = true },
                new() { ProjectId = p2.Id, UserId = selin.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-15), IsActive = true },
                // P3
                new() { ProjectId = p3.Id, UserId = ahmet.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-90), IsActive = true },
                new() { ProjectId = p3.Id, UserId = burak.Id,  Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-88), IsActive = true },
                new() { ProjectId = p3.Id, UserId = zeynep.Id, Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-85), IsActive = true },
                // Viewer — member of all projects (read-only by global role)
                new() { ProjectId = p1.Id, UserId = viewer.Id, Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-60), IsActive = true },
                new() { ProjectId = p2.Id, UserId = viewer.Id, Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-20), IsActive = true },
                new() { ProjectId = p3.Id, UserId = viewer.Id, Role = ProjectMemberRole.Member, JoinedAt = now.AddDays(-90), IsActive = true },
            };

            db.ProjectMembers.AddRange(members);
            await db.SaveChangesAsync();

            // --- Tasks ---
            var tasks = new List<TaskModel>
            {
                // P1 tasks
                new() {
                    Title = "Kullanıcı kimlik doğrulama modülü",
                    Description = "JWT tabanlı login/register akışının geliştirilmesi.",
                    ProjectId = p1.Id, CreatedByUserId = zeynep.Id, AssignedToUserId = burak.Id,
                    Status = Models.TaskStatus.Done, Priority = TaskPriority.High,
                    EstimatedHours = 16, DueDate = now.AddDays(-30),
                    CreatedAt = now.AddDays(-55), CompletedAt = now.AddDays(-32)
                },
                new() {
                    Title = "Ürün listeleme sayfası",
                    Description = "Filtreleme, sıralama ve sayfalama özellikli ürün listesi.",
                    ProjectId = p1.Id, CreatedByUserId = zeynep.Id, AssignedToUserId = selin.Id,
                    Status = Models.TaskStatus.InReview, Priority = TaskPriority.High,
                    EstimatedHours = 20, DueDate = now.AddDays(5),
                    CreatedAt = now.AddDays(-40)
                },
                new() {
                    Title = "Sepet ve ödeme akışı",
                    Description = "Alışveriş sepeti ve ödeme entegrasyonu.",
                    ProjectId = p1.Id, CreatedByUserId = burak.Id, AssignedToUserId = burak.Id,
                    Status = Models.TaskStatus.InProgress, Priority = TaskPriority.Critical,
                    EstimatedHours = 32, DueDate = now.AddDays(15),
                    CreatedAt = now.AddDays(-35)
                },
                new() {
                    Title = "Admin paneli tasarımı",
                    Description = "Yönetim paneli wireframe ve UI bileşenleri.",
                    ProjectId = p1.Id, CreatedByUserId = zeynep.Id, AssignedToUserId = murat.Id,
                    Status = Models.TaskStatus.Todo, Priority = TaskPriority.Medium,
                    EstimatedHours = 12, DueDate = now.AddDays(20),
                    CreatedAt = now.AddDays(-20)
                },
                new() {
                    Title = "Performans testleri",
                    Description = "Yük testleri ve darboğaz analizi.",
                    ProjectId = p1.Id, CreatedByUserId = zeynep.Id, AssignedToUserId = null,
                    Status = Models.TaskStatus.Todo, Priority = TaskPriority.Low,
                    EstimatedHours = 8, DueDate = now.AddDays(28),
                    CreatedAt = now.AddDays(-10)
                },

                // P2 tasks
                new() {
                    Title = "Kullanıcı araştırması ve persona",
                    Description = "Hedef kitle analizi ve kullanıcı personaları.",
                    ProjectId = p2.Id, CreatedByUserId = ahmet.Id, AssignedToUserId = murat.Id,
                    Status = Models.TaskStatus.InProgress, Priority = TaskPriority.High,
                    EstimatedHours = 10, DueDate = now.AddDays(10),
                    CreatedAt = now.AddDays(-18)
                },
                new() {
                    Title = "Yeni marka kılavuzu",
                    Description = "Renk paleti, tipografi ve ikon seti belirleme.",
                    ProjectId = p2.Id, CreatedByUserId = ahmet.Id, AssignedToUserId = murat.Id,
                    Status = Models.TaskStatus.Todo, Priority = TaskPriority.Medium,
                    EstimatedHours = 8, DueDate = now.AddDays(25),
                    CreatedAt = now.AddDays(-15)
                },
                new() {
                    Title = "Ana ekran prototip",
                    Description = "Figma ile interaktif prototip hazırlama.",
                    ProjectId = p2.Id, CreatedByUserId = murat.Id, AssignedToUserId = murat.Id,
                    Status = Models.TaskStatus.Todo, Priority = TaskPriority.Medium,
                    EstimatedHours = 14, DueDate = now.AddDays(40),
                    CreatedAt = now.AddDays(-10)
                },

                // P3 tasks (all done)
                new() {
                    Title = "Veri kaynakları entegrasyonu",
                    Description = "PostgreSQL ve harici API'lerden veri toplama.",
                    ProjectId = p3.Id, CreatedByUserId = ahmet.Id, AssignedToUserId = burak.Id,
                    Status = Models.TaskStatus.Done, Priority = TaskPriority.High,
                    EstimatedHours = 24, DueDate = now.AddDays(-40),
                    CreatedAt = now.AddDays(-85), CompletedAt = now.AddDays(-45)
                },
                new() {
                    Title = "Dashboard UI geliştirme",
                    Description = "Grafik ve tablo bileşenleri ile interaktif panel.",
                    ProjectId = p3.Id, CreatedByUserId = ahmet.Id, AssignedToUserId = selin.Id,
                    Status = Models.TaskStatus.Done, Priority = TaskPriority.High,
                    EstimatedHours = 30, DueDate = now.AddDays(-15),
                    CreatedAt = now.AddDays(-70), CompletedAt = now.AddDays(-18)
                },
                new() {
                    Title = "Rapor export özelliği",
                    Description = "PDF ve Excel formatında rapor indirme.",
                    ProjectId = p3.Id, CreatedByUserId = burak.Id, AssignedToUserId = burak.Id,
                    Status = Models.TaskStatus.Done, Priority = TaskPriority.Medium,
                    EstimatedHours = 10, DueDate = now.AddDays(-8),
                    CreatedAt = now.AddDays(-50), CompletedAt = now.AddDays(-10)
                },
            };

            db.Tasks.AddRange(tasks);
            await db.SaveChangesAsync();

            // --- Comments ---
            var comments = new List<CommentModel>
            {
                new() { TaskId = tasks[0].Id, UserId = burak.Id,  Content = "Kimlik doğrulama akışı tamamlandı, PR açıldı.",              CreatedAt = now.AddDays(-33) },
                new() { TaskId = tasks[0].Id, UserId = zeynep.Id, Content = "Harika iş, merge ettim. Testler geçti.",                     CreatedAt = now.AddDays(-32) },
                new() { TaskId = tasks[1].Id, UserId = selin.Id,  Content = "Filtreleme özelliği hazır, review bekliyor.",               CreatedAt = now.AddDays(-5)  },
                new() { TaskId = tasks[1].Id, UserId = zeynep.Id, Content = "Sıralama için küçük bir düzeltme gerekiyor.",                CreatedAt = now.AddDays(-4)  },
                new() { TaskId = tasks[2].Id, UserId = burak.Id,  Content = "Iyzico entegrasyonu %60 tamamlandı.",                        CreatedAt = now.AddDays(-3)  },
                new() { TaskId = tasks[5].Id, UserId = murat.Id,  Content = "İlk kullanıcı görüşmeleri planlandı, 5 kişiyle yapılacak.", CreatedAt = now.AddDays(-16) },
                new() { TaskId = tasks[8].Id, UserId = burak.Id,  Content = "Tüm kaynaklar başarıyla entegre edildi.",                   CreatedAt = now.AddDays(-45) },
                new() { TaskId = tasks[9].Id, UserId = selin.Id,  Content = "Dashboard production'a alındı, performans iyi.",            CreatedAt = now.AddDays(-18) },
                new() { ProjectId = p1.Id,    UserId = ahmet.Id,  Content = "Sprint 2 review toplantısı Cuma saat 14:00'te.",            CreatedAt = now.AddDays(-7)  },
                new() { ProjectId = p3.Id,    UserId = zeynep.Id, Content = "Proje başarıyla tamamlandı, ekip tebrik edildi.",           CreatedAt = now.AddDays(-5)  },
            };

            db.Comments.AddRange(comments);
            await db.SaveChangesAsync();

            // --- Task Histories ---
            var histories = new List<TaskHistoriesModel>
            {
                new() { TaskId = tasks[0].Id, ChangedByUserId = burak.Id,  ChangeType = TaskChangeType.StatusChanged, OldValue = "Todo",       NewValue = "InProgress", Description = "Göreve başlandı",       CreatedAt = now.AddDays(-50) },
                new() { TaskId = tasks[0].Id, ChangedByUserId = burak.Id,  ChangeType = TaskChangeType.StatusChanged, OldValue = "InProgress", NewValue = "InReview",   Description = "Review'a alındı",       CreatedAt = now.AddDays(-34) },
                new() { TaskId = tasks[0].Id, ChangedByUserId = zeynep.Id, ChangeType = TaskChangeType.StatusChanged, OldValue = "InReview",   NewValue = "Done",       Description = "Onaylandı, kapatıldı", CreatedAt = now.AddDays(-32) },
                new() { TaskId = tasks[1].Id, ChangedByUserId = selin.Id,  ChangeType = TaskChangeType.StatusChanged, OldValue = "Todo",       NewValue = "InProgress", Description = "Geliştirme başladı",   CreatedAt = now.AddDays(-30) },
                new() { TaskId = tasks[1].Id, ChangedByUserId = selin.Id,  ChangeType = TaskChangeType.StatusChanged, OldValue = "InProgress", NewValue = "InReview",   Description = "PR açıldı",            CreatedAt = now.AddDays(-5)  },
                new() { TaskId = tasks[2].Id, ChangedByUserId = burak.Id,  ChangeType = TaskChangeType.StatusChanged, OldValue = "Todo",       NewValue = "InProgress", Description = "Entegrasyon başladı",  CreatedAt = now.AddDays(-25) },
            };

            db.TaskHistories.AddRange(histories);
            await db.SaveChangesAsync();

            // --- Time Logs ---
            var timeLogs = new List<TaskTimeLogModel>
            {
                new() { TaskId = tasks[0].Id, UserId = burak.Id,  Hours = 4,  Description = "Backend auth servisi",  WorkDate = now.AddDays(-50), CreatedAt = now.AddDays(-50) },
                new() { TaskId = tasks[0].Id, UserId = burak.Id,  Hours = 6,  Description = "JWT middleware",        WorkDate = now.AddDays(-48), CreatedAt = now.AddDays(-48) },
                new() { TaskId = tasks[0].Id, UserId = burak.Id,  Hours = 5,  Description = "Test ve düzeltme",      WorkDate = now.AddDays(-34), CreatedAt = now.AddDays(-34) },
                new() { TaskId = tasks[1].Id, UserId = selin.Id,  Hours = 8,  Description = "Listeleme bileşeni",    WorkDate = now.AddDays(-30), CreatedAt = now.AddDays(-30) },
                new() { TaskId = tasks[1].Id, UserId = selin.Id,  Hours = 6,  Description = "Filtre ve sıralama",    WorkDate = now.AddDays(-20), CreatedAt = now.AddDays(-20) },
                new() { TaskId = tasks[2].Id, UserId = burak.Id,  Hours = 8,  Description = "Sepet mantığı",         WorkDate = now.AddDays(-10), CreatedAt = now.AddDays(-10) },
                new() { TaskId = tasks[2].Id, UserId = burak.Id,  Hours = 7,  Description = "Ödeme entegrasyonu",    WorkDate = now.AddDays(-5),  CreatedAt = now.AddDays(-5)  },
                new() { TaskId = tasks[8].Id, UserId = burak.Id,  Hours = 8,  Description = "DB bağlantıları",       WorkDate = now.AddDays(-80), CreatedAt = now.AddDays(-80) },
                new() { TaskId = tasks[9].Id, UserId = selin.Id,  Hours = 8,  Description = "Chart bileşenleri",     WorkDate = now.AddDays(-60), CreatedAt = now.AddDays(-60) },
            };

            db.TaskTimeLogs.AddRange(timeLogs);
            await db.SaveChangesAsync();
        }
    }
}
