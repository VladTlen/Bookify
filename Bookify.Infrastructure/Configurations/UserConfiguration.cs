using Bookify.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Bookify.Infrastructure.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
	public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<User> builder)
	{
		builder.ToTable("users");

		builder.HasKey(user => user.Id);

		builder.Property(user => user.FirstName)
			.HasMaxLength(200)
			.HasConversion(firstName => firstName.Value, value => new FirstName(value));

		builder.Property(user => user.LastName)
			.HasMaxLength(200)
			.HasConversion(lastName => lastName.Value, value => new LastName(value));

		builder.Property(user => user.Email)
			.HasMaxLength(400)
			.HasConversion(email => email.Value, value => new Domain.Users.Email(value));

		builder.HasIndex(user => user.Email).IsUnique();

		builder.HasIndex(user => user.IdentityId).IsUnique();

		builder.HasMany(user => user.Roles)
			.WithMany()
			.UsingEntity<Dictionary<string, object>>(
				"RoleUser",
				role => role
					.HasOne<Role>()
					.WithMany()
					.HasForeignKey("RolesId")
					.HasConstraintName("fk_role_user_role_roles_id")
					.OnDelete(DeleteBehavior.Cascade),
				user => user
					.HasOne<User>()
					.WithMany()
					.HasForeignKey("UsersId")
					.HasConstraintName("fk_role_user_user_users_id")
					.OnDelete(DeleteBehavior.Cascade),
				join =>
				{
					join.ToTable("role_user");
					join.HasKey("RolesId", "UsersId").HasName("pk_role_user");
					join.HasIndex("UsersId").HasDatabaseName("ix_role_user_users_id");
					join.Property<int>("RolesId").HasColumnName("roles_id");
					join.Property<Guid>("UsersId").HasColumnName("users_id");
				});
	}
}
