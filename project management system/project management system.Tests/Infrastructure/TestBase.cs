using System.Net.Http.Headers;
using project_management_system.Models;

namespace project_management_system.Tests.Infrastructure;

public abstract class TestBase
{
    protected readonly CustomWebApplicationFactory Factory;

    // Seeded user IDs (InMemory auto-increments from 1 in seed order)
    protected const int AdminId = 1;   // admin@demo.com   Role=Admin
    protected const int AhmetId = 2;   // ahmet@demo.com   Role=ProjectManager  owns p2,p3
    protected const int ZeynepId = 3;  // zeynep@demo.com  Role=ProjectManager  owns p1
    protected const int BurakId = 4;   // burak@demo.com   Role=TeamMember
    protected const int SelinId = 5;   // selin@demo.com   Role=TeamMember
    protected const int MuratId = 6;   // murat@demo.com   Role=TeamMember
    protected const int ViewerId = 7;  // viewer@demo.com  Role=Viewer, member of p1,p2,p3

    // Seeded project IDs
    protected const int P1Id = 1;  // E-Ticaret Platformu  owner=Zeynep
    protected const int P2Id = 2;  // Mobil Uygulama       owner=Ahmet
    protected const int P3Id = 3;  // Veri Analitik        owner=Ahmet

    // Seeded task IDs (tasks 1-5 in P1, 6-8 in P2, 9-11 in P3)
    protected const int Task1Id = 1;  // P1, done,       assigned to Burak
    protected const int Task2Id = 2;  // P1, in-review,  assigned to Selin
    protected const int Task6Id = 6;  // P2, in-progress, assigned to Murat

    // Seeded comment IDs
    protected const int Comment1Id = 1;  // on Task1, by Burak
    protected const int Comment9Id = 9;  // on P1, by Ahmet

    protected TestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
    }

    protected HttpClient CreateClient(int userId, string email, RoleEnum role)
    {
        var client = Factory.CreateClient();
        var token = TokenHelper.Generate(userId, email, role);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected HttpClient AdminClient()      => CreateClient(AdminId,  "admin@demo.com",  RoleEnum.Admin);
    protected HttpClient AhmetClient()      => CreateClient(AhmetId,  "ahmet@demo.com",  RoleEnum.ProjectManager);
    protected HttpClient ZeynepClient()     => CreateClient(ZeynepId, "zeynep@demo.com", RoleEnum.ProjectManager);
    protected HttpClient BurakClient()      => CreateClient(BurakId,  "burak@demo.com",  RoleEnum.TeamMember);
    protected HttpClient SelinClient()      => CreateClient(SelinId,  "selin@demo.com",  RoleEnum.TeamMember);
    protected HttpClient MuratClient()      => CreateClient(MuratId,  "murat@demo.com",  RoleEnum.TeamMember);
    protected HttpClient ViewerClient()     => CreateClient(ViewerId, "viewer@demo.com", RoleEnum.Viewer);
    protected HttpClient AnonymousClient()  => Factory.CreateClient();
}
