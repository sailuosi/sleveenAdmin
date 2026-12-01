-- sf_proc_relation 表/列注释（SQL Server MS_Description）；可重复执行
-- 表由 SailHostSchemaInitializer 创建后执行本脚本

IF OBJECT_ID(N'dbo.sf_proc_relation', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_proc_relation 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_proc_relation';

DECLARE @props TABLE (
  col sysname NULL,
  descr nvarchar(500) NOT NULL
);
INSERT INTO @props (col, descr) VALUES
  (NULL, N'流程实例关联（Host 产品表；单向 Source→Target）'),
  (N'id', N'主键'),
  (N'source_pi_id', N'当前办理实例 Id（关联方）'),
  (N'target_pi_id', N'被关联流程实例 Id'),
  (N'target_process_id', N'被关联流程定义 Id 冗余'),
  (N'target_process_name', N'被关联流程名称冗余'),
  (N'target_title', N'被关联实例标题冗余'),
  (N'target_process_state', N'被关联实例状态冗余'),
  (N'creator_id', N'关联操作人账号'),
  (N'creator_name', N'关联操作人显示名'),
  (N'created_at', N'关联时间');

DECLARE @col sysname, @descr nvarchar(500), @level2type varchar(128), @name sysname;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT col, descr FROM @props;
OPEN c;
FETCH NEXT FROM c INTO @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
  SET @level2type = CASE WHEN @col IS NULL THEN NULL ELSE 'COLUMN' END;
  SET @name = @col;

  IF @col IS NULL
  BEGIN
    IF EXISTS (
      SELECT 1 FROM sys.extended_properties ep
      INNER JOIN sys.tables t ON ep.major_id = t.object_id
      INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
      WHERE ep.minor_id = 0 AND ep.name = N'MS_Description'
        AND s.name = @schema AND t.name = @table)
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
