
using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ShiftPlanner.Data;

#nullable disable

namespace ShiftPlanner.Data.Migrations
{
    [DbContext(typeof(ShiftPlannerDbContext))]
    [Migration("20261122210359_AddStaffingRequirements")]
    partial class AddStaffingRequirements
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.15")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Employee", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasMaxLength(254)
                        .HasColumnType("nvarchar(254)");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.Property<decimal>("HourlyRate")
                        .HasPrecision(10, 2)
                        .HasColumnType("decimal(10,2)");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bit")
                        .HasDefaultValue(true);

                    b.Property<int>("MaxWeeklyHours")
                        .HasColumnType("int");

                    b.Property<string>("PersonnelNumber")
                        .IsRequired()
                        .HasMaxLength(10)
                        .IsUnicode(false)
                        .HasColumnType("varchar(10)");

                    b.Property<int>("RoleId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("Email")
                        .IsUnique();

                    b.HasIndex("PersonnelNumber")
                        .IsUnique();

                    b.HasIndex("RoleId", "FullName");

                    b.ToTable("Employees", t =>
                        {
                            t.HasCheckConstraint("CK_Employees_HourlyRate", "[HourlyRate] >= 0");

                            t.HasCheckConstraint("CK_Employees_MaxWeeklyHours", "[MaxWeeklyHours] BETWEEN 1 AND 60");
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.EmployeeQualification", b =>
                {
                    b.Property<int>("EmployeeId")
                        .HasColumnType("int");

                    b.Property<int>("QualificationId")
                        .HasColumnType("int");

                    b.Property<DateOnly>("ObtainedOn")
                        .HasColumnType("date");

                    b.HasKey("EmployeeId", "QualificationId");

                    b.HasIndex("QualificationId");

                    b.ToTable("EmployeeQualifications");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Qualification", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(150)
                        .HasColumnType("nvarchar(150)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Qualifications");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Name = "Робота з касовим апаратом"
                        },
                        new
                        {
                            Id = 2,
                            Name = "Керування навантажувачем"
                        },
                        new
                        {
                            Id = 3,
                            Name = "Перша медична допомога"
                        },
                        new
                        {
                            Id = 4,
                            Name = "Санітарна книжка"
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Role", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("Roles");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Name = "Касир"
                        },
                        new
                        {
                            Id = 2,
                            Name = "Продавець-консультант"
                        },
                        new
                        {
                            Id = 3,
                            Name = "Комірник"
                        },
                        new
                        {
                            Id = 4,
                            Name = "Старший зміни"
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Shift", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("EndsAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.Property<int>("RequiredEmployees")
                        .HasColumnType("int");

                    b.Property<int>("ShiftTypeId")
                        .HasColumnType("int");

                    b.Property<DateTime>("StartsAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<DateTime>("UpdatedAt")
                        .ValueGeneratedOnAdd()
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)")
                        .HasDefaultValueSql("SYSUTCDATETIME()");

                    b.Property<byte[]>("Version")
                        .IsConcurrencyToken()
                        .IsRequired()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("rowversion");

                    b.Property<int>("WorkZoneId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ShiftTypeId");

                    b.HasIndex("StartsAt");

                    b.HasIndex("WorkZoneId", "StartsAt");

                    b.ToTable("Shifts", t =>
                        {
                            t.HasCheckConstraint("CK_Shifts_Period", "[EndsAt] > [StartsAt]");

                            t.HasCheckConstraint("CK_Shifts_RequiredEmployees", "[RequiredEmployees] BETWEEN 1 AND 20");
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.ShiftAssignment", b =>
                {
                    b.Property<int>("ShiftId")
                        .HasColumnType("int");

                    b.Property<int>("EmployeeId")
                        .HasColumnType("int");

                    b.Property<DateTime>("AssignedAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.HasKey("ShiftId", "EmployeeId");

                    b.HasIndex("EmployeeId");

                    b.ToTable("ShiftAssignments");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.ShiftType", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("DurationHours")
                        .HasColumnType("int");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.Property<TimeOnly>("StartTime")
                        .HasColumnType("time");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("ShiftTypes", t =>
                        {
                            t.HasCheckConstraint("CK_ShiftTypes_Duration", "[DurationHours] BETWEEN 1 AND 12");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            DurationHours = 8,
                            Name = "Ранкова",
                            StartTime = new TimeOnly(6, 0, 0)
                        },
                        new
                        {
                            Id = 2,
                            DurationHours = 8,
                            Name = "Денна",
                            StartTime = new TimeOnly(14, 0, 0)
                        },
                        new
                        {
                            Id = 3,
                            DurationHours = 8,
                            Name = "Нічна",
                            StartTime = new TimeOnly(22, 0, 0)
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.StaffingRequirement", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("MinEmployees")
                        .HasColumnType("int");

                    b.Property<int>("RoleId")
                        .HasColumnType("int");

                    b.Property<int>("WorkZoneId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("RoleId");

                    b.HasIndex("WorkZoneId", "RoleId")
                        .IsUnique();

                    b.ToTable("StaffingRequirements", t =>
                        {
                            t.HasCheckConstraint("CK_StaffingRequirements_MinEmployees", "[MinEmployees] BETWEEN 1 AND 20");
                        });

                    b.HasData(
                        new
                        {
                            Id = 1,
                            MinEmployees = 2,
                            RoleId = 1,
                            WorkZoneId = 1
                        },
                        new
                        {
                            Id = 2,
                            MinEmployees = 1,
                            RoleId = 2,
                            WorkZoneId = 2
                        },
                        new
                        {
                            Id = 3,
                            MinEmployees = 1,
                            RoleId = 3,
                            WorkZoneId = 3
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.SwapRequest", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Comment")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<int?>("CounterShiftId")
                        .HasColumnType("int");

                    b.Property<DateTime>("CreatedAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.Property<DateTime?>("DecidedAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.Property<int>("FromEmployeeId")
                        .HasColumnType("int");

                    b.Property<int>("ShiftId")
                        .HasColumnType("int");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<int>("ToEmployeeId")
                        .HasColumnType("int");

                    b.Property<string>("Type")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.HasKey("Id");

                    b.HasIndex("CounterShiftId");

                    b.HasIndex("FromEmployeeId");

                    b.HasIndex("ShiftId");

                    b.HasIndex("Status");

                    b.HasIndex("ToEmployeeId");

                    b.ToTable("SwapRequests", t =>
                        {
                            t.HasCheckConstraint("CK_SwapRequests_CounterShift", "([Type] = 'Swap' AND [CounterShiftId] IS NOT NULL) OR ([Type] = 'Transfer' AND [CounterShiftId] IS NULL)");

                            t.HasCheckConstraint("CK_SwapRequests_Employees", "[FromEmployeeId] <> [ToEmployeeId]");
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Unavailability", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("EmployeeId")
                        .HasColumnType("int");

                    b.Property<DateTime>("EndsAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasMaxLength(300)
                        .HasColumnType("nvarchar(300)");

                    b.Property<DateTime>("StartsAt")
                        .HasPrecision(0)
                        .HasColumnType("datetime2(0)");

                    b.HasKey("Id");

                    b.HasIndex("EmployeeId", "StartsAt");

                    b.ToTable("Unavailabilities", t =>
                        {
                            t.HasCheckConstraint("CK_Unavailabilities_Period", "[EndsAt] > [StartsAt]");
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.WorkZone", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Description")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.HasKey("Id");

                    b.HasIndex("Name")
                        .IsUnique();

                    b.ToTable("WorkZones");

                    b.HasData(
                        new
                        {
                            Id = 1,
                            Description = "Касова зона біля виходу",
                            Name = "Каса"
                        },
                        new
                        {
                            Id = 2,
                            Description = "Консультування покупців і викладка товару",
                            Name = "Торговий зал"
                        },
                        new
                        {
                            Id = 3,
                            Description = "Приймання та відвантаження товару",
                            Name = "Склад"
                        });
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Employee", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Role", "Role")
                        .WithMany("Employees")
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Role");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.EmployeeQualification", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Employee", "Employee")
                        .WithMany("Qualifications")
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.Qualification", "Qualification")
                        .WithMany("Employees")
                        .HasForeignKey("QualificationId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("Employee");

                    b.Navigation("Qualification");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Shift", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.ShiftType", "ShiftType")
                        .WithMany("Shifts")
                        .HasForeignKey("ShiftTypeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.WorkZone", "WorkZone")
                        .WithMany("Shifts")
                        .HasForeignKey("WorkZoneId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("ShiftType");

                    b.Navigation("WorkZone");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.ShiftAssignment", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Employee", "Employee")
                        .WithMany("Assignments")
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.Shift", "Shift")
                        .WithMany("Assignments")
                        .HasForeignKey("ShiftId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Employee");

                    b.Navigation("Shift");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.StaffingRequirement", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Role", "Role")
                        .WithMany()
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.WorkZone", "WorkZone")
                        .WithMany()
                        .HasForeignKey("WorkZoneId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Role");

                    b.Navigation("WorkZone");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.SwapRequest", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Shift", "CounterShift")
                        .WithMany()
                        .HasForeignKey("CounterShiftId")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("ShiftPlanner.Data.Entities.Employee", "FromEmployee")
                        .WithMany()
                        .HasForeignKey("FromEmployeeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.Shift", "Shift")
                        .WithMany()
                        .HasForeignKey("ShiftId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("ShiftPlanner.Data.Entities.Employee", "ToEmployee")
                        .WithMany()
                        .HasForeignKey("ToEmployeeId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("CounterShift");

                    b.Navigation("FromEmployee");

                    b.Navigation("Shift");

                    b.Navigation("ToEmployee");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Unavailability", b =>
                {
                    b.HasOne("ShiftPlanner.Data.Entities.Employee", "Employee")
                        .WithMany("Unavailabilities")
                        .HasForeignKey("EmployeeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Employee");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Employee", b =>
                {
                    b.Navigation("Assignments");

                    b.Navigation("Qualifications");

                    b.Navigation("Unavailabilities");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Qualification", b =>
                {
                    b.Navigation("Employees");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Role", b =>
                {
                    b.Navigation("Employees");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.Shift", b =>
                {
                    b.Navigation("Assignments");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.ShiftType", b =>
                {
                    b.Navigation("Shifts");
                });

            modelBuilder.Entity("ShiftPlanner.Data.Entities.WorkZone", b =>
                {
                    b.Navigation("Shifts");
                });
#pragma warning restore 612, 618
        }
    }
}
