using Microsoft.EntityFrameworkCore;
using PetAdoption.Web.Models;

namespace PetAdoption.Web.Data;

public class PetAdoptionContext : DbContext
{
    public PetAdoptionContext(DbContextOptions<PetAdoptionContext> options) : base(options)
    {
    }

    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<User> Users => Set<User>();
    public DbSet<AdoptionRequest> AdoptionRequests => Set<AdoptionRequest>();
}