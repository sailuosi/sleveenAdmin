-- sf_preselect_assignee / sf_picked_assignee：assignee_role 存量加列 + 索引 + MS_Description；可重复执行
-- 新库可由 SailHostSchemaInitializer 按实体建出后再跑本脚本补注释与索引

-- ========== sf_preselect_assignee ==========
IF OBJECT_ID(N'dbo.sf_preselect_assignee', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_preselect_assignee 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

IF COL_LENGTH(N'dbo.sf_preselect_assignee', N'assignee_role') IS NULL
BEGIN
  ALTER TABLE dbo.sf_preselect_assignee ADD assignee_role int NOT NULL
    CONSTRAINT DF_sf_preselect_assignee_role DEFAULT (0);
END
GO

IF NOT EXISTS (
  SELECT 1 FROM sys.indexes
  WHERE name = N'IX_sf_preselect_pi_act_role'
    AND object_id = OBJECT_ID(N'dbo.sf_preselect_assignee'))
BEGIN
  CREATE NONCLUSTERED INDEX IX_sf_preselect_pi_act_role
    ON dbo.sf_preselect_assignee (process_instance_id, activity_id, assignee_role);
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_preselect_assignee';
DECLARE @col sysname = N'assignee_role';
DECLARE @descr nvarchar(500) = N'办理角色：0 主办 / 1 协办 / 2 知会；缺省 0';

IF EXISTS (
  SELECT 1 FROM sys.extended_properties ep
  INNER JOIN sys.tables t ON ep.major_id = t.object_id
  INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
  INNER JOIN sys.columns c2 ON c2.object_id = t.object_id AND c2.column_id = ep.minor_id
  WHERE ep.name = N'MS_Description' AND s.name = @schema AND t.name = @table AND c2.name = @col)
  EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
    @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
    @level2type=N'COLUMN', @level2name=@col;
ELSE
  EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
    @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
    @level2type=N'COLUMN', @level2name=@col;
GO

-- ========== sf_picked_assignee ==========
IF OBJECT_ID(N'dbo.sf_picked_assignee', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_picked_assignee 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

IF COL_LENGTH(N'dbo.sf_picked_assignee', N'assignee_role') IS NULL
BEGIN
  ALTER TABLE dbo.sf_picked_assignee ADD assignee_role int NOT NULL
    CONSTRAINT DF_sf_picked_assignee_role DEFAULT (0);
END
GO

IF NOT EXISTS (
  SELECT 1 FROM sys.indexes
  WHERE name = N'IX_sf_picked_pi_act_role'
    AND object_id = OBJECT_ID(N'dbo.sf_picked_assignee'))
BEGIN
  CREATE NONCLUSTERED INDEX IX_sf_picked_pi_act_role
    ON dbo.sf_picked_assignee (process_instance_id, activity_id, assignee_role);
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_picked_assignee';
DECLARE @col sysname = N'assignee_role';
DECLARE @descr nvarchar(500) = N'办理角色：0 主办 / 1 协办 / 2 知会；缺省 0';

IF EXISTS (
  SELECT 1 FROM sys.extended_properties ep
  INNER JOIN sys.tables t ON ep.major_id = t.object_id
  INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
  INNER JOIN sys.columns c2 ON c2.object_id = t.object_id AND c2.column_id = ep.minor_id
  WHERE ep.name = N'MS_Description' AND s.name = @schema AND t.name = @table AND c2.name = @col)
  EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
    @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
    @level2type=N'COLUMN', @level2name=@col;
ELSE
  EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
    @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table,
    @level2type=N'COLUMN', @level2name=@col;
GO
