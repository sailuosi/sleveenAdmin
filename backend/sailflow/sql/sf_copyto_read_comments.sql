-- sf_copyto_read 表/列注释（SQL Server MS_Description）；可重复执行
-- 表由 SailHostSchemaInitializer 创建后执行本脚本

IF OBJECT_ID(N'dbo.sf_copyto_read', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_copyto_read 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_copyto_read';

DECLARE @props TABLE (
  col sysname NULL,
  descr nvarchar(500) NOT NULL
);
INSERT INTO @props (col, descr) VALUES
  (NULL, N'抄送已阅状态（Host 附表，关联 sf_proc_copyto）'),
  (N'id', N'主键'),
  (N'process_copyto_id', N'抄送记录 Id（sf_proc_copyto.ct_id）'),
  (N'user_id', N'已阅用户账号'),
  (N'read_time', N'已阅时间');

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
