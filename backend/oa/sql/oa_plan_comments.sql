-- OA 日程表 MS_Description（可重复执行）。请先启动 Host 由 OaDbInitializer 建表。

IF OBJECT_ID(N'dbo.oa_plan', N'U') IS NULL
BEGIN
  RAISERROR(N'oa_plan 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @props TABLE (tbl sysname NOT NULL, col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (tbl, col, descr) VALUES
  (N'oa_plan', NULL, N'个人/共享日程'),
  (N'oa_plan', N'id', N'主键'),
  (N'oa_plan', N'owner_account', N'日程归属账号'),
  (N'oa_plan', N'start_at', N'开始时间'),
  (N'oa_plan', N'end_at', N'结束时间'),
  (N'oa_plan', N'title', N'标题'),
  (N'oa_plan', N'content', N'正文'),
  (N'oa_plan', N'is_shared', N'1=共享可见'),
  (N'oa_plan', N'is_closed', N'1=已完成/关闭'),
  (N'oa_plan', N'is_remind', N'是否提醒'),
  (N'oa_plan', N'remind_at', N'提醒时刻'),
  (N'oa_plan', N'remind_before_minutes', N'提前提醒分钟'),
  (N'oa_plan', N'maker', N'创建人（指派时为指派人）'),
  (N'oa_plan', N'action_type', N'0手工/2流程预留'),
  (N'oa_plan', N'source_id', N'来源业务 Id'),
  (N'oa_plan', N'dist_from_id', N'指派源日程 Id'),
  (N'oa_plan', N'create_time', N'创建时间'),
  (N'oa_plan', N'update_time', N'更新时间'),
  (N'oa_plan_attach', NULL, N'日程附件'),
  (N'oa_plan_attach', N'id', N'主键'),
  (N'oa_plan_attach', N'plan_id', N'日程 Id'),
  (N'oa_plan_attach', N'file_id', N'SysFile Id'),
  (N'oa_plan_attach', N'file_name', N'显示名'),
  (N'oa_plan_attach', N'file_size', N'大小'),
  (N'oa_plan_attach', N'order_no', N'排序'),
  (N'oa_plan_attach', N'create_time', N'创建时间');

DECLARE @tbl sysname, @col sysname, @descr nvarchar(500);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT tbl, col, descr FROM @props;
OPEN c;
FETCH NEXT FROM c INTO @tbl, @col, @descr;
WHILE @@FETCH_STATUS = 0
BEGIN
  IF OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@tbl), N'U') IS NOT NULL
  BEGIN
    IF @col IS NULL
    BEGIN
      IF EXISTS (
        SELECT 1 FROM sys.extended_properties ep
        INNER JOIN sys.tables t ON ep.major_id = t.object_id
        WHERE ep.class = 1 AND ep.minor_id = 0 AND ep.name = N'MS_Description'
          AND SCHEMA_NAME(t.schema_id) = @schema AND t.name = @tbl)
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description', @value = @descr,
          @level0type = N'SCHEMA', @level0name = @schema, @level1type = N'TABLE', @level1name = @tbl;
      ELSE
        EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = @descr,
          @level0type = N'SCHEMA', @level0name = @schema, @level1type = N'TABLE', @level1name = @tbl;
    END
    ELSE IF COL_LENGTH(QUOTENAME(@schema) + N'.' + QUOTENAME(@tbl), @col) IS NOT NULL
    BEGIN
      IF EXISTS (
        SELECT 1 FROM sys.extended_properties ep
        INNER JOIN sys.tables t ON ep.major_id = t.object_id
        INNER JOIN sys.columns c2 ON ep.major_id = c2.object_id AND ep.minor_id = c2.column_id
        WHERE ep.class = 1 AND ep.name = N'MS_Description'
          AND SCHEMA_NAME(t.schema_id) = @schema AND t.name = @tbl AND c2.name = @col)
        EXEC sys.sp_updateextendedproperty @name = N'MS_Description', @value = @descr,
          @level0type = N'SCHEMA', @level0name = @schema,
          @level1type = N'TABLE', @level1name = @tbl,
          @level2type = N'COLUMN', @level2name = @col;
      ELSE
        EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = @descr,
          @level0type = N'SCHEMA', @level0name = @schema,
          @level1type = N'TABLE', @level1name = @tbl,
          @level2type = N'COLUMN', @level2name = @col;
    END
  END
  FETCH NEXT FROM c INTO @tbl, @col, @descr;
END
CLOSE c;
DEALLOCATE c;
GO
