-- sf_surrogate：发起人部门 / 提醒人增量列 + MS_Description；可重复执行
-- 新库亦可由 SailHostSchemaInitializer 按实体建出后再跑本脚本补注释

IF OBJECT_ID(N'dbo.sf_surrogate', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_surrogate 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

IF COL_LENGTH(N'dbo.sf_surrogate', N'starter_dept_codes') IS NULL
  ALTER TABLE dbo.sf_surrogate ADD starter_dept_codes nvarchar(1000) NULL;
GO

IF COL_LENGTH(N'dbo.sf_surrogate', N'starter_dept_names') IS NULL
  ALTER TABLE dbo.sf_surrogate ADD starter_dept_names nvarchar(1000) NULL;
GO

IF COL_LENGTH(N'dbo.sf_surrogate', N'notify_user_ids') IS NULL
  ALTER TABLE dbo.sf_surrogate ADD notify_user_ids nvarchar(500) NULL;
GO

IF COL_LENGTH(N'dbo.sf_surrogate', N'notify_user_names') IS NULL
  ALTER TABLE dbo.sf_surrogate ADD notify_user_names nvarchar(500) NULL;
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_surrogate';
DECLARE @props TABLE (col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (col, descr) VALUES
  (NULL, N'委托代批配置：建任务 Filter 按委托人并入代理人，写 ProxySignId'),
  (N'id', N'主键'),
  (N'grantor_id', N'委托人 Account / SignId'),
  (N'grantor_name', N'委托人姓名'),
  (N'agent_id', N'代理人 Account / SignId'),
  (N'agent_name', N'代理人姓名'),
  (N'process_id', N'流程定义 Id；NULL=全部流程'),
  (N'starter_dept_codes', N'流程发起人所在部门编码（逗号分隔，O_OrgNo 或 HR_OrganizeOID）；空=默认代理'),
  (N'starter_dept_names', N'流程发起人所在部门名称（展示用，逗号分隔）'),
  (N'notify_user_ids', N'提醒相关人员 Account（逗号分隔）'),
  (N'notify_user_names', N'提醒相关人员姓名（展示用，逗号分隔）'),
  (N'enabled', N'1=启用；其它=停用'),
  (N'start_at', N'生效开始时间（UTC）'),
  (N'end_at', N'生效结束时间（UTC）'),
  (N'weight', N'代理人票权；默认 1'),
  (N'updated_at', N'更新时间（UTC）'),
  (N'created_at', N'创建时间（UTC）');

DECLARE @col sysname, @descr nvarchar(500);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT col, descr FROM @props;
OPEN c;
FETCH NEXT FROM c INTO @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
  IF @col IS NULL
  BEGIN
    IF EXISTS (
      SELECT 1 FROM sys.extended_properties ep
      INNER JOIN sys.tables t ON ep.major_id = t.object_id
      INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
      WHERE ep.minor_id = 0 AND ep.name = N'MS_Description' AND s.name = @schema AND t.name = @table)
      EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table;
    ELSE
      EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
        @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@table;
  END
  ELSE IF COL_LENGTH(QUOTENAME(@schema) + '.' + QUOTENAME(@table), @col) IS NOT NULL
  BEGIN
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
  END
  FETCH NEXT FROM c INTO @col, @descr;
END
CLOSE c; DEALLOCATE c;
GO
