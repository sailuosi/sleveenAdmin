-- sf_process_meta.instruction_html 列注释（SQL Server MS_Description）；可重复执行
-- 列由 SailHostSchemaInitializer upsert 建出后执行本脚本

IF OBJECT_ID(N'dbo.sf_process_meta', N'U') IS NULL
BEGIN
  RAISERROR(N'sf_process_meta 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

IF COL_LENGTH(N'dbo.sf_process_meta', N'instruction_html') IS NULL
BEGIN
  RAISERROR(N'instruction_html 列不存在，请先启动 Host 同步列', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @table sysname = N'sf_process_meta';
DECLARE @col sysname = N'instruction_html';
DECLARE @descr nvarchar(500) = N'流程说明（富文本 HTML；办理页「流程说明」页签）';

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
