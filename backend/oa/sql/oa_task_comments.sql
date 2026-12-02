-- OA 工作任务表 MS_Description（可重复执行）。请先启动 Host 由 OaDbInitializer 建表。

IF OBJECT_ID(N'dbo.oa_task', N'U') IS NULL
BEGIN
  RAISERROR(N'oa_task 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @props TABLE (tbl sysname NOT NULL, col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (tbl, col, descr) VALUES
  (N'oa_task', NULL, N'工作任务主表'),
  (N'oa_task', N'id', N'主键'),
  (N'oa_task', N'title', N'任务名称'),
  (N'oa_task', N'content', N'正文'),
  (N'oa_task', N'leader', N'负责人 Account'),
  (N'oa_task', N'leader_name', N'负责人显示名'),
  (N'oa_task', N'creator', N'创建人 Account'),
  (N'oa_task', N'creator_name', N'创建人显示名'),
  (N'oa_task', N'start_date', N'开始日期'),
  (N'oa_task', N'end_date', N'结束日期'),
  (N'oa_task', N'workday', N'完成时限（天）'),
  (N'oa_task', N'progress', N'进度 0-100'),
  (N'oa_task', N'priority', N'0低/1中/2高/3紧急'),
  (N'oa_task', N'task_kind', N'任务类型'),
  (N'oa_task', N'status', N'未开始/进行中/已完成/已关闭'),
  (N'oa_task', N'parent_id', N'父任务 Id'),
  (N'oa_task', N'project_id', N'相关项目（可选）'),
  (N'oa_task', N'problems', N'存在问题'),
  (N'oa_task', N'create_time', N'创建时间'),
  (N'oa_task', N'update_time', N'更新时间'),
  (N'oa_task_assignee', NULL, N'任务协作人'),
  (N'oa_task_assignee', N'id', N'主键'),
  (N'oa_task_assignee', N'task_id', N'所属任务'),
  (N'oa_task_assignee', N'account', N'协作人 Account'),
  (N'oa_task_assignee', N'display_name', N'显示名'),
  (N'oa_task_assignee', N'create_time', N'创建时间'),
  (N'oa_task_report', NULL, N'任务进度汇报'),
  (N'oa_task_report', N'id', N'主键'),
  (N'oa_task_report', N'task_id', N'所属任务'),
  (N'oa_task_report', N'report_user', N'汇报人'),
  (N'oa_task_report', N'report_user_name', N'汇报人显示名'),
  (N'oa_task_report', N'report_time', N'汇报时间'),
  (N'oa_task_report', N'progress', N'本次进度'),
  (N'oa_task_report', N'situation', N'任务情况'),
  (N'oa_task_report', N'problems', N'存在问题'),
  (N'oa_task_report', N'progress_status', N'进度情况'),
  (N'oa_task_report', N'create_time', N'创建时间'),
  (N'oa_task_reply', NULL, N'任务短回复'),
  (N'oa_task_reply', N'id', N'主键'),
  (N'oa_task_reply', N'task_id', N'所属任务'),
  (N'oa_task_reply', N'reply_user', N'回复人'),
  (N'oa_task_reply', N'reply_user_name', N'回复人显示名'),
  (N'oa_task_reply', N'content', N'内容'),
  (N'oa_task_reply', N'create_time', N'创建时间'),
  (N'oa_task_attach', NULL, N'任务附件元数据'),
  (N'oa_task_attach', N'id', N'主键'),
  (N'oa_task_attach', N'task_id', N'所属任务'),
  (N'oa_task_attach', N'file_id', N'SysFile Id'),
  (N'oa_task_attach', N'name', N'文件名'),
  (N'oa_task_attach', N'file_size', N'字节大小'),
  (N'oa_task_attach', N'order_no', N'排序'),
  (N'oa_task_attach', N'create_time', N'创建时间');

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
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        WHERE ep.minor_id = 0 AND ep.name = N'MS_Description' AND s.name = @schema AND t.name = @tbl)
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
          @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@tbl;
      ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
          @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@tbl;
    END
    ELSE IF COL_LENGTH(QUOTENAME(@schema) + N'.' + QUOTENAME(@tbl), @col) IS NOT NULL
    BEGIN
      IF EXISTS (
        SELECT 1 FROM sys.extended_properties ep
        INNER JOIN sys.tables t ON ep.major_id = t.object_id
        INNER JOIN sys.schemas s ON t.schema_id = s.schema_id
        INNER JOIN sys.columns c2 ON c2.object_id = t.object_id AND c2.column_id = ep.minor_id
        WHERE ep.name = N'MS_Description' AND s.name = @schema AND t.name = @tbl AND c2.name = @col)
        EXEC sys.sp_updateextendedproperty @name=N'MS_Description', @value=@descr,
          @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@tbl,
          @level2type=N'COLUMN', @level2name=@col;
      ELSE
        EXEC sys.sp_addextendedproperty @name=N'MS_Description', @value=@descr,
          @level0type=N'SCHEMA', @level0name=@schema, @level1type=N'TABLE', @level1name=@tbl,
          @level2type=N'COLUMN', @level2name=@col;
    END
  END
  FETCH NEXT FROM c INTO @tbl, @col, @descr;
END
CLOSE c; DEALLOCATE c;
GO
