IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Qualifications] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(150) NOT NULL,
    CONSTRAINT [PK_Qualifications] PRIMARY KEY ([Id])
);

CREATE TABLE [Roles] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
);

CREATE TABLE [ShiftTypes] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [StartTime] time NOT NULL,
    [DurationHours] int NOT NULL,
    CONSTRAINT [PK_ShiftTypes] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_ShiftTypes_Duration] CHECK ([DurationHours] BETWEEN 1 AND 12)
);

CREATE TABLE [WorkZones] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(500) NULL,
    CONSTRAINT [PK_WorkZones] PRIMARY KEY ([Id])
);

CREATE TABLE [Employees] (
    [Id] int NOT NULL IDENTITY,
    [PersonnelNumber] varchar(10) NOT NULL,
    [FullName] nvarchar(150) NOT NULL,
    [Email] nvarchar(254) NOT NULL,
    [RoleId] int NOT NULL,
    [HourlyRate] decimal(10,2) NOT NULL,
    [MaxWeeklyHours] int NOT NULL,
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Employees_HourlyRate] CHECK ([HourlyRate] >= 0),
    CONSTRAINT [CK_Employees_MaxWeeklyHours] CHECK ([MaxWeeklyHours] BETWEEN 1 AND 60),
    CONSTRAINT [FK_Employees_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Shifts] (
    [Id] int NOT NULL IDENTITY,
    [WorkZoneId] int NOT NULL,
    [ShiftTypeId] int NOT NULL,
    [StartsAt] datetime2(0) NOT NULL,
    [EndsAt] datetime2(0) NOT NULL,
    [RequiredEmployees] int NOT NULL,
    [Status] nvarchar(20) NOT NULL,
    [UpdatedAt] datetime2(0) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Shifts] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Shifts_Period] CHECK ([EndsAt] > [StartsAt]),
    CONSTRAINT [CK_Shifts_RequiredEmployees] CHECK ([RequiredEmployees] BETWEEN 1 AND 20),
    CONSTRAINT [FK_Shifts_ShiftTypes_ShiftTypeId] FOREIGN KEY ([ShiftTypeId]) REFERENCES [ShiftTypes] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Shifts_WorkZones_WorkZoneId] FOREIGN KEY ([WorkZoneId]) REFERENCES [WorkZones] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [EmployeeQualifications] (
    [EmployeeId] int NOT NULL,
    [QualificationId] int NOT NULL,
    [ObtainedOn] date NOT NULL,
    CONSTRAINT [PK_EmployeeQualifications] PRIMARY KEY ([EmployeeId], [QualificationId]),
    CONSTRAINT [FK_EmployeeQualifications_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_EmployeeQualifications_Qualifications_QualificationId] FOREIGN KEY ([QualificationId]) REFERENCES [Qualifications] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Unavailabilities] (
    [Id] int NOT NULL IDENTITY,
    [EmployeeId] int NOT NULL,
    [StartsAt] datetime2(0) NOT NULL,
    [EndsAt] datetime2(0) NOT NULL,
    [Reason] nvarchar(300) NOT NULL,
    CONSTRAINT [PK_Unavailabilities] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Unavailabilities_Period] CHECK ([EndsAt] > [StartsAt]),
    CONSTRAINT [FK_Unavailabilities_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [ShiftAssignments] (
    [ShiftId] int NOT NULL,
    [EmployeeId] int NOT NULL,
    [AssignedAt] datetime2(0) NOT NULL,
    CONSTRAINT [PK_ShiftAssignments] PRIMARY KEY ([ShiftId], [EmployeeId]),
    CONSTRAINT [FK_ShiftAssignments_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ShiftAssignments_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [SwapRequests] (
    [Id] int NOT NULL IDENTITY,
    [Type] nvarchar(20) NOT NULL,
    [ShiftId] int NOT NULL,
    [FromEmployeeId] int NOT NULL,
    [ToEmployeeId] int NOT NULL,
    [CounterShiftId] int NULL,
    [Status] nvarchar(20) NOT NULL,
    [Comment] nvarchar(500) NULL,
    [CreatedAt] datetime2(0) NOT NULL,
    [DecidedAt] datetime2(0) NULL,
    CONSTRAINT [PK_SwapRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_SwapRequests_CounterShift] CHECK (([Type] = 'Swap' AND [CounterShiftId] IS NOT NULL) OR ([Type] = 'Transfer' AND [CounterShiftId] IS NULL)),
    CONSTRAINT [CK_SwapRequests_Employees] CHECK ([FromEmployeeId] <> [ToEmployeeId]),
    CONSTRAINT [FK_SwapRequests_Employees_FromEmployeeId] FOREIGN KEY ([FromEmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SwapRequests_Employees_ToEmployeeId] FOREIGN KEY ([ToEmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SwapRequests_Shifts_CounterShiftId] FOREIGN KEY ([CounterShiftId]) REFERENCES [Shifts] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SwapRequests_Shifts_ShiftId] FOREIGN KEY ([ShiftId]) REFERENCES [Shifts] ([Id]) ON DELETE CASCADE
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Qualifications]'))
    SET IDENTITY_INSERT [Qualifications] ON;
INSERT INTO [Qualifications] ([Id], [Name])
VALUES (1, N'Робота з касовим апаратом'),
(2, N'Керування навантажувачем'),
(3, N'Перша медична допомога'),
(4, N'Санітарна книжка');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Qualifications]'))
    SET IDENTITY_INSERT [Qualifications] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
    SET IDENTITY_INSERT [Roles] ON;
INSERT INTO [Roles] ([Id], [Name])
VALUES (1, N'Касир'),
(2, N'Продавець-консультант'),
(3, N'Комірник'),
(4, N'Старший зміни');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Roles]'))
    SET IDENTITY_INSERT [Roles] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DurationHours', N'Name', N'StartTime') AND [object_id] = OBJECT_ID(N'[ShiftTypes]'))
    SET IDENTITY_INSERT [ShiftTypes] ON;
INSERT INTO [ShiftTypes] ([Id], [DurationHours], [Name], [StartTime])
VALUES (1, 8, N'Ранкова', '06:00:00'),
(2, 8, N'Денна', '14:00:00'),
(3, 8, N'Нічна', '22:00:00');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'DurationHours', N'Name', N'StartTime') AND [object_id] = OBJECT_ID(N'[ShiftTypes]'))
    SET IDENTITY_INSERT [ShiftTypes] OFF;

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[WorkZones]'))
    SET IDENTITY_INSERT [WorkZones] ON;
INSERT INTO [WorkZones] ([Id], [Description], [Name])
VALUES (1, N'Касова зона біля виходу', N'Каса'),
(2, N'Консультування покупців і викладка товару', N'Торговий зал'),
(3, N'Приймання та відвантаження товару', N'Склад');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Description', N'Name') AND [object_id] = OBJECT_ID(N'[WorkZones]'))
    SET IDENTITY_INSERT [WorkZones] OFF;

CREATE INDEX [IX_EmployeeQualifications_QualificationId] ON [EmployeeQualifications] ([QualificationId]);

CREATE UNIQUE INDEX [IX_Employees_Email] ON [Employees] ([Email]);

CREATE UNIQUE INDEX [IX_Employees_PersonnelNumber] ON [Employees] ([PersonnelNumber]);

CREATE INDEX [IX_Employees_RoleId_FullName] ON [Employees] ([RoleId], [FullName]);

CREATE UNIQUE INDEX [IX_Qualifications_Name] ON [Qualifications] ([Name]);

CREATE UNIQUE INDEX [IX_Roles_Name] ON [Roles] ([Name]);

CREATE INDEX [IX_ShiftAssignments_EmployeeId] ON [ShiftAssignments] ([EmployeeId]);

CREATE INDEX [IX_Shifts_ShiftTypeId] ON [Shifts] ([ShiftTypeId]);

CREATE INDEX [IX_Shifts_StartsAt] ON [Shifts] ([StartsAt]);

CREATE INDEX [IX_Shifts_WorkZoneId_StartsAt] ON [Shifts] ([WorkZoneId], [StartsAt]);

CREATE UNIQUE INDEX [IX_ShiftTypes_Name] ON [ShiftTypes] ([Name]);

CREATE INDEX [IX_SwapRequests_CounterShiftId] ON [SwapRequests] ([CounterShiftId]);

CREATE INDEX [IX_SwapRequests_FromEmployeeId] ON [SwapRequests] ([FromEmployeeId]);

CREATE INDEX [IX_SwapRequests_ShiftId] ON [SwapRequests] ([ShiftId]);

CREATE INDEX [IX_SwapRequests_Status] ON [SwapRequests] ([Status]);

CREATE INDEX [IX_SwapRequests_ToEmployeeId] ON [SwapRequests] ([ToEmployeeId]);

CREATE INDEX [IX_Unavailabilities_EmployeeId_StartsAt] ON [Unavailabilities] ([EmployeeId], [StartsAt]);

CREATE UNIQUE INDEX [IX_WorkZones_Name] ON [WorkZones] ([Name]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261122210121_InitialCreate', N'10.0.15');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [StaffingRequirements] (
    [Id] int NOT NULL IDENTITY,
    [WorkZoneId] int NOT NULL,
    [RoleId] int NOT NULL,
    [MinEmployees] int NOT NULL,
    CONSTRAINT [PK_StaffingRequirements] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_StaffingRequirements_MinEmployees] CHECK ([MinEmployees] BETWEEN 1 AND 20),
    CONSTRAINT [FK_StaffingRequirements_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StaffingRequirements_WorkZones_WorkZoneId] FOREIGN KEY ([WorkZoneId]) REFERENCES [WorkZones] ([Id]) ON DELETE CASCADE
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'MinEmployees', N'RoleId', N'WorkZoneId') AND [object_id] = OBJECT_ID(N'[StaffingRequirements]'))
    SET IDENTITY_INSERT [StaffingRequirements] ON;
INSERT INTO [StaffingRequirements] ([Id], [MinEmployees], [RoleId], [WorkZoneId])
VALUES (1, 2, 1, 1),
(2, 1, 2, 2),
(3, 1, 3, 3);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'MinEmployees', N'RoleId', N'WorkZoneId') AND [object_id] = OBJECT_ID(N'[StaffingRequirements]'))
    SET IDENTITY_INSERT [StaffingRequirements] OFF;

CREATE INDEX [IX_StaffingRequirements_RoleId] ON [StaffingRequirements] ([RoleId]);

CREATE UNIQUE INDEX [IX_StaffingRequirements_WorkZoneId_RoleId] ON [StaffingRequirements] ([WorkZoneId], [RoleId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261122210359_AddStaffingRequirements', N'10.0.15');

COMMIT;
GO

