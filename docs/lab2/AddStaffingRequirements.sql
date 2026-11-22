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

