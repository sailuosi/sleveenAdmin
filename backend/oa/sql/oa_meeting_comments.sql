-- OA 会议表 MS_Description（可重复执行）。请先启动 Host 由 OaDbInitializer 建表。

IF OBJECT_ID(N'dbo.oa_meeting', N'U') IS NULL
BEGIN
  RAISERROR(N'oa_meeting 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @props TABLE (tbl sysname NOT NULL, col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (tbl, col, descr) VALUES
  (N'oa_meeting_room', NULL, N'会议室主数据'),
  (N'oa_meeting_room', N'id', N'主键'),
  (N'oa_meeting_room', N'name', N'会议室名称'),
  (N'oa_meeting_room', N'capacity', N'容量'),
  (N'oa_meeting_room', N'equipment', N'设备说明'),
  (N'oa_meeting_room', N'enabled', N'1启用'),
  (N'oa_meeting_room', N'remark', N'备注'),
  (N'oa_meeting_room', N'create_time', N'创建时间'),
  (N'oa_meeting_room', N'update_time', N'更新时间'),
  (N'oa_meeting', NULL, N'会议预订'),
  (N'oa_meeting', N'id', N'主键'),
  (N'oa_meeting', N'title', N'会议名称'),
  (N'oa_meeting', N'room_id', N'会议室 Id'),
  (N'oa_meeting', N'room_name', N'会议室名称冗余'),
  (N'oa_meeting', N'applicant', N'申请人 Account'),
  (N'oa_meeting', N'applicant_name', N'申请人显示名'),
  (N'oa_meeting', N'start_at', N'开始时间'),
  (N'oa_meeting', N'end_at', N'结束时间'),
  (N'oa_meeting', N'topic', N'议题'),
  (N'oa_meeting', N'content', N'内容'),
  (N'oa_meeting', N'setup_req', N'布置及物品要求'),
  (N'oa_meeting', N'attendee_count', N'参会人数'),
  (N'oa_meeting', N'status', N'draft/pending/approved/rejected/cancelled'),
  (N'oa_meeting', N'approve_remark', N'审批意见'),
  (N'oa_meeting', N'process_instance_id', N'流程实例（可空）'),
  (N'oa_meeting', N'create_time', N'创建时间'),
  (N'oa_meeting', N'update_time', N'更新时间'),
  (N'oa_meeting_attendee', NULL, N'会议参会人'),
  (N'oa_meeting_attendee', N'id', N'主键'),
  (N'oa_meeting_attendee', N'meeting_id', N'会议 Id'),
  (N'oa_meeting_attendee', N'account', N'Account'),
  (N'oa_meeting_attendee', N'display_name', N'显示名'),
  (N'oa_meeting_attendee', N'create_time', N'创建时间'),
  (N'oa_meeting_receipt', NULL, N'会议回执'),
  (N'oa_meeting_receipt', N'id', N'主键'),
  (N'oa_meeting_receipt', N'meeting_id', N'会议 Id'),
  (N'oa_meeting_receipt', N'account', N'参会人'),
  (N'oa_meeting_receipt', N'display_name', N'显示名'),
  (N'oa_meeting_receipt', N'is_attend', N'-1未回/0不参加/1参加'),
  (N'oa_meeting_receipt', N'is_read', N'已阅'),
  (N'oa_meeting_receipt', N'remark', N'备注'),
  (N'oa_meeting_receipt', N'create_time', N'创建时间'),
  (N'oa_meeting_receipt', N'update_time', N'更新时间'),
  (N'oa_meeting_attend_record', NULL, N'参会记录'),
  (N'oa_meeting_attend_record', N'id', N'主键'),
  (N'oa_meeting_attend_record', N'meeting_id', N'会议 Id'),
  (N'oa_meeting_attend_record', N'account', N'人员'),
  (N'oa_meeting_attend_record', N'display_name', N'显示名'),
  (N'oa_meeting_attend_record', N'attend_time', N'参会时间'),
  (N'oa_meeting_attend_record', N'file_id', N'附件 FileId'),
  (N'oa_meeting_attend_record', N'remark', N'备注'),
  (N'oa_meeting_attend_record', N'create_time', N'创建时间'),
  (N'oa_meeting_attach', NULL, N'会议附件'),
  (N'oa_meeting_attach', N'id', N'主键'),
  (N'oa_meeting_attach', N'meeting_id', N'会议 Id'),
  (N'oa_meeting_attach', N'file_id', N'SysFile Id'),
  (N'oa_meeting_attach', N'name', N'文件名'),
  (N'oa_meeting_attach', N'file_size', N'大小'),
  (N'oa_meeting_attach', N'order_no', N'排序'),
  (N'oa_meeting_attach', N'create_time', N'创建时间');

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
