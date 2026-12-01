-- sf_admin_operation 表/列注释（SQL Server MS_Description）；可重复执行
IF OBJECT_ID(N'dbo.sf_admin_operation', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_admin_operation 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_admin_operation';
DECLARE @props TABLE (col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (col, descr) VALUES
  (NULL, N'流程运维操作审计（强制结束/门户补推等）'),
  (N'id', N'主键'),
  (N'op_type', N'操作类型：ForceTerminate / PortalSyncPush'),
  (N'process_instance_id', N'流程实例 Id'),
  (N'process_id', N'流程定义 Id'),
  (N'operator_account', N'操作人账号'),
  (N'operator_name', N'操作人姓名'),
  (N'reason', N'原因说明'),
  (N'payload_json', N'请求/结果摘要 JSON'),
  (N'is_success', N'是否成功 Y/N'),
  (N'result', N'结果消息'),
  (N'created_at', N'操作时间');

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
