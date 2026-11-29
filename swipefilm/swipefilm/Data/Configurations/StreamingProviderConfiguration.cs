using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using swipefilm.Models;

namespace swipefilm.Data.Configurations
{
    public class StreamingProviderConfiguration : IEntityTypeConfiguration<StreamingProvider>
    {
        public void Configure(EntityTypeBuilder<StreamingProvider> builder)
        {
            builder.HasKey(p => p.Id);
            builder.Property(p => p.Id).ValueGeneratedNever(); // id TMDB
            builder.Property(p => p.Name).IsRequired();

            // Plateformes mondiales retenues (ids TMDB vérifiés pour le Canada).
            builder.HasData(
                new StreamingProvider { Id = 8, Name = "Netflix", LogoPath = "/rK1KljqmbvO9HQa1PBFLILWah72.png", DisplayPriority = 1 },
                new StreamingProvider { Id = 119, Name = "Prime Video", LogoPath = "/gMZdpavHmxFNnLpMHwVxfqeux2g.png", DisplayPriority = 2 },
                new StreamingProvider { Id = 337, Name = "Disney+", LogoPath = "/5eZ872CghnHFLB1j8grszbrx0dx.png", DisplayPriority = 3 },
                new StreamingProvider { Id = 350, Name = "Apple TV+", LogoPath = null, DisplayPriority = 4 },
                new StreamingProvider { Id = 531, Name = "Paramount+", LogoPath = "/pkx3klJlwW5JdtaulvDx6hDNtch.png", DisplayPriority = 5 },
                new StreamingProvider { Id = 283, Name = "Crunchyroll", LogoPath = "/uFL3c4Cq8M6WoLymlC5Y8bmGytV.png", DisplayPriority = 6 });
        }
    }

    public class ProviderAvailabilityConfiguration : IEntityTypeConfiguration<ProviderAvailability>
    {
        public void Configure(EntityTypeBuilder<ProviderAvailability> builder)
        {
            builder.HasKey(a => a.Id);
            builder.Property(a => a.Region).HasMaxLength(2).IsRequired();

            builder.ToTable(t => t.HasCheckConstraint(
                "CK_ProviderAvailabilities_MovieXorSeries",
                "(\"MovieId\" IS NULL) <> (\"SeriesId\" IS NULL)"));

            builder.HasIndex(a => new { a.ProviderId, a.Region, a.MovieId })
                .IsUnique().HasFilter("\"MovieId\" IS NOT NULL");
            builder.HasIndex(a => new { a.ProviderId, a.Region, a.SeriesId })
                .IsUnique().HasFilter("\"SeriesId\" IS NOT NULL");
            builder.HasIndex(a => new { a.Region, a.ProviderId });

            builder.HasOne(a => a.Provider).WithMany(p => p.Availabilities)
                .HasForeignKey(a => a.ProviderId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(a => a.Movie).WithMany()
                .HasForeignKey(a => a.MovieId).OnDelete(DeleteBehavior.Cascade);
            builder.HasOne(a => a.Series).WithMany()
                .HasForeignKey(a => a.SeriesId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
