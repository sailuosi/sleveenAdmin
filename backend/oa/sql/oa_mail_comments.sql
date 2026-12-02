-- OA 邮件表 MS_Description（可重复执行）。请先启动 Host 由 OaDbInitializer 建表。

IF OBJECT_ID(N'dbo.oa_mail', N'U') IS NULL
BEGIN
  RAISERROR(N'oa_mail 不存在，请先启动 Host 建表', 16, 1);
  RETURN;
END
GO

DECLARE @schema sysname = N'dbo';
DECLARE @props TABLE (tbl sysname NOT NULL, col sysname NULL, descr nvarchar(500) NOT NULL);
INSERT INTO @props (tbl, col, descr) VALUES
  (N'oa_mail', NULL, N'内部邮件主表（个人/部门身份）'),
  (N'oa_mail', N'id', N'主键'),
  (N'oa_mail', N'thread_id', N'同次发送收件副本共享发件行 Id'),
  (N'oa_mail', N'title', N'主题'),
  (N'oa_mail', N'content', N'正文 HTML'),
  (N'oa_mail', N'sender', N'发件身份 Account 或 dept@{orgNo}'),
  (N'oa_mail', N'sender_name', N'发件显示名'),
  (N'oa_mail', N'receiver', N'本行收件身份'),
  (N'oa_mail', N'receiver_name', N'收件显示名'),
  (N'oa_mail', N'receivers_to', N'收件人列表（逗号）'),
  (N'oa_mail', N'receivers_cc', N'抄送'),
  (N'oa_mail', N'receivers_bcc', N'密送'),
  (N'oa_mail', N'box', N'0收件/1已发/2草稿'),
  (N'oa_mail', N'is_read', N'0未读/1已读'),
  (N'oa_mail', N'is_sent', N'0草稿/1已发'),
  (N'oa_mail', N'is_dustbin', N'收件人垃圾箱'),
  (N'oa_mail', N'is_sender_dustbin', N'发件人垃圾箱'),
  (N'oa_mail', N'msg_level', N'0普通/1重要/2紧急'),
  (N'oa_mail', N'receipt_state', N'回执状态'),
  (N'oa_mail', N'send_time', N'发送时间'),
  (N'oa_mail', N'create_time', N'创建时间'),
  (N'oa_mail', N'parent_id', N'回复/转发来源'),
  (N'oa_mail', N'recalled', N'1已撤回'),
  (N'oa_mail_attach', NULL, N'内部邮件附件元数据'),
  (N'oa_mail_attach', N'id', N'主键'),
  (N'oa_mail_attach', N'mail_id', N'所属邮件'),
  (N'oa_mail_attach', N'file_id', N'SysFile Id'),
  (N'oa_mail_attach', N'name', N'文件名'),
  (N'oa_mail_attach', N'file_size', N'字节大小'),
  (N'oa_mail_attach', N'order_no', N'排序'),
  (N'oa_mail_attach', N'create_time', N'创建时间'),
  (N'oa_mail_dept_agent', NULL, N'部门邮箱代理'),
  (N'oa_mail_dept_agent', N'id', N'主键'),
  (N'oa_mail_dept_agent', N'dept_code', N'被代理部门 OrgNo'),
  (N'oa_mail_dept_agent', N'agent_dept_code', N'代理部门 OrgNo'),
  (N'oa_mail_dept_agent', N'agent_account', N'代理用户 Account'),
  (N'oa_mail_dept_agent', N'agented', N'1启用'),
  (N'oa_mail_dept_agent', N'agent_date', N'设置日期'),
  (N'oa_mail_dept_agent', N'create_time', N'创建时间'),
  (N'oa_ext_account', NULL, N'外部邮箱账号 IMAP/SMTP'),
  (N'oa_ext_account', N'id', N'主键'),
  (N'oa_ext_account', N'owner_account', N'所属用户'),
  (N'oa_ext_account', N'email', N'邮箱地址'),
  (N'oa_ext_account', N'email_user', N'登录名'),
  (N'oa_ext_account', N'email_pwd', N'密码'),
  (N'oa_ext_account', N'imap_host', N'IMAP 主机'),
  (N'oa_ext_account', N'imap_port', N'IMAP 端口'),
  (N'oa_ext_account', N'imap_ssl', N'IMAP SSL'),
  (N'oa_ext_account', N'smtp_host', N'SMTP 主机'),
  (N'oa_ext_account', N'smtp_port', N'SMTP 端口'),
  (N'oa_ext_account', N'smtp_ssl', N'SMTP SSL'),
  (N'oa_ext_account', N'is_default', N'默认账号'),
  (N'oa_ext_account', N'create_time', N'创建时间'),
  (N'oa_ext_account', N'update_time', N'更新时间'),
  (N'oa_ext_mail', NULL, N'外部邮件缓存'),
  (N'oa_ext_mail', N'id', N'主键'),
  (N'oa_ext_mail', N'account_id', N'外部账号 Id'),
  (N'oa_ext_mail', N'owner_account', N'所属用户'),
  (N'oa_ext_mail', N'email_uid', N'IMAP UID'),
  (N'oa_ext_mail', N'subject', N'主题'),
  (N'oa_ext_mail', N'content', N'正文'),
  (N'oa_ext_mail', N'sender', N'发件人'),
  (N'oa_ext_mail', N'receiver', N'收件人'),
  (N'oa_ext_mail', N'copy_receiver', N'抄送'),
  (N'oa_ext_mail', N'blind_receiver', N'密送'),
  (N'oa_ext_mail', N'box', N'0收件/1已发/2草稿'),
  (N'oa_ext_mail', N'is_read', N'已读'),
  (N'oa_ext_mail', N'is_html', N'HTML 正文'),
  (N'oa_ext_mail', N'is_dustbin', N'垃圾箱'),
  (N'oa_ext_mail', N'msg_level', N'级别'),
  (N'oa_ext_mail', N'send_time', N'发送/收信时间'),
  (N'oa_ext_mail', N'create_time', N'创建时间'),
  (N'oa_ext_attach', NULL, N'外部邮件附件'),
  (N'oa_ext_attach', N'id', N'主键'),
  (N'oa_ext_attach', N'mail_id', N'所属邮件'),
  (N'oa_ext_attach', N'file_id', N'SysFile Id'),
  (N'oa_ext_attach', N'name', N'文件名'),
  (N'oa_ext_attach', N'file_size', N'大小'),
  (N'oa_ext_attach', N'order_no', N'排序'),
  (N'oa_ext_attach', N'create_time', N'创建时间'),
  (N'oa_ext_recent', NULL, N'外部邮件最近收件人'),
  (N'oa_ext_recent', N'id', N'主键'),
  (N'oa_ext_recent', N'owner_account', N'所属用户'),
  (N'oa_ext_recent', N'email_addr', N'邮箱地址'),
  (N'oa_ext_recent', N'display_name', N'显示名'),
  (N'oa_ext_recent', N'send_date', N'最近发送时间'),
  (N'oa_ext_recent', N'is_delete', N'软删');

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
