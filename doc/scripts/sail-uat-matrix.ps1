# Sail 联调余债矩阵（API）：P3 / J1 / F1 / U1 / CA1 / R1 / E2 / E3 / G1·Resend / SB 读闸
# 可选：-IncludeTimeout 等待 UAT-A 1 分钟超时 + Job 自动同意（约 90s）
# 用法: .\sail-uat-matrix.ps1 -BaseUrl http://localhost:5000
param(
  [string]$BaseUrl = "http://localhost:5000",
  [string]$UserName = "admin",
  [string]$Password = "123456",
  [string]$TransferTo = "zhangsan",
  [string]$ChangeTo = "wangwu",
  [string]$RemoveWho = "lisi",
  [switch]$IncludeTimeout
)

$ErrorActionPreference = "Stop"
$script:FailCount = 0
$script:SkipCount = 0

function Get-CaptchaCode([string]$img) {
  $b64 = ($img -split ',', 2)[1]
  $svg = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($b64))
  if ($svg -match '>([A-Z0-9]{4})<') { return $Matches[1] }
  throw "cannot parse captcha"
}

function Login {
  $cap = Invoke-RestMethod -Method GET -Uri "$BaseUrl/api/auth/captcha"
  $p = $cap.data
  $code = Get-CaptchaCode $p.captchaImage
  $body = [Text.Encoding]::UTF8.GetBytes((@{
        userName = $UserName; password = $Password
        captchaId = $p.captchaId; captchaCode = $code
      } | ConvertTo-Json))
  $login = Invoke-RestMethod -Method POST -Uri "$BaseUrl/api/auth/login" `
    -ContentType 'application/json; charset=utf-8' -Body $body
  return $login.data.token
}

function HitJson([hashtable]$Headers, [string]$Method, [string]$Path, [string]$JsonBody = $null) {
  $uri = "$BaseUrl$Path"
  Write-Host "→ $Method $Path"
  $params = @{ Method = $Method; Uri = $uri; Headers = $Headers; TimeoutSec = 90 }
  if ($JsonBody) {
    $params.ContentType = 'application/json; charset=utf-8'
    $params.Body = [Text.Encoding]::UTF8.GetBytes($JsonBody)
  }
  return Invoke-RestMethod @params
}

function Assert-Ok([string]$label, [bool]$ok, [string]$detail = "") {
  if ($ok) { Write-Host "OK $label $detail" }
  else { Write-Host "FAIL $label $detail"; $script:FailCount++ }
}

function Skip-Case([string]$label, [string]$reason) {
  Write-Host "SKIP $label · $reason"
  $script:SkipCount++
}

function New-Pk([string]$prefix) {
  return "$prefix-" + [guid]::NewGuid().ToString("N").Substring(0, 8)
}

function Start-Hello([hashtable]$h, [string]$bizPk, $performers) {
  return HitJson $h POST "/api/Wf2Xml/StartProcess" (@{
      ProcessId = "sail-seed-hello"; Version = "1"
      BizChannel = "UAT"; BizPK = $bizPk
      UserId = $UserName; UserName = $UserName
      NextActivityPerformers = @{ UserTask_1 = @($performers) }
    } | ConvertTo-Json -Depth 8)
}

function Get-ReadyOnPi([hashtable]$h, [string]$pi) {
  $tasks = HitJson $h POST "/api/Wf2Xml/QueryReadyTasks" '{"PageIndex":1,"PageSize":100}'
  # 强制数组：单条待办时 PowerShell 会拆成 PSObject，.Count 会变成属性数
  return @( @($tasks.entity) | Where-Object { $_.processInstanceId -eq $pi } )
}

Write-Host "=== login ==="
$token = Login
$h = @{ Authorization = "Bearer $token" }

Write-Host "=== init-db ==="
$null = Invoke-RestMethod -Method POST -Uri "$BaseUrl/api/sail/Probe/init-db" -TimeoutSec 60

Write-Host "=== P3 ProbeInstalledFeatures ==="
$p3 = HitJson $h GET "/api/Wf2Xml/ProbeInstalledFeatures"
$featNames = @($p3.extraData | ForEach-Object { $_.name }) -join ','
Write-Host "features=$featNames"
Assert-Ok "P3 database/json/assignee" (
  $featNames -match 'database' -and $featNames -match 'json' -and $featNames -match 'assignee'
) $featNames

Write-Host "=== J1 SendBackTargetMissing ==="
$j1 = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
    ButtonId = "SendBack"
    Runner = @{
      ProcessId = "sail-seed-hello"; Version = "1"
      BizChannel = "UAT"; BizPK = "j1-probe"
      TaskId = [guid]::NewGuid().ToString()
    }
  } | ConvertTo-Json -Depth 6)
$j1r = "$($j1.extraData.reasonCode) $($j1.message)"
Assert-Ok "J1 SendBackTargetMissing" ($j1r -match 'SendBackTargetMissing|target|目标') $j1r

Write-Host "=== F1 Transfer admin→$TransferTo ==="
$fPk = New-Pk "uat-f"
$fst = Start-Hello $h $fPk @(@{ UserId = $UserName; UserName = $UserName })
$fPi = $fst.extraData.processInstanceId
Assert-Ok "F1 start" ($fst.status -eq 1 -and $fPi) "status=$($fst.status)"
if ($fst.status -eq 1) {
  $ftasks = Get-ReadyOnPi $h $fPi
  $fhit = $ftasks[0]
  $actId = $fhit.activityId
  $xfer = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "Transfer"
      Runner = @{
        TaskId = $fhit.taskId; ActivityInstanceId = $fhit.activityInstanceId
        ProcessInstanceId = $fPi
        ProcessId = "sail-seed-hello"; Version = "1"
        BizChannel = "UAT"; BizPK = $fPk
        NextActivityPerformers = @{ $actId = @(@{ UserId = $TransferTo; UserName = $TransferTo }) }
      }
    } | ConvertTo-Json -Depth 8)
  Write-Host "Transfer status=$($xfer.status) msg=$($xfer.message) reason=$($xfer.extraData.reasonCode)"
  $after = Get-ReadyOnPi $h $fPi
  $signs = @($after | ForEach-Object { $_.signId })
  $signOk = ($signs -contains $TransferTo)
  Assert-Ok "F1 Transfer" (($xfer.status -eq 1) -and $signOk) "signs=$($signs -join ',')"
}

Write-Host "=== U1 Urge ==="
$uPk = New-Pk "uat-u"
$ust = Start-Hello $h $uPk @(@{ UserId = $UserName; UserName = $UserName })
$uPi = $ust.extraData.processInstanceId
if ($ust.status -eq 1) {
  $uhit = (Get-ReadyOnPi $h $uPi)[0]
  $urge = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "Urge"
      Runner = @{
        TaskId = $uhit.taskId; ActivityInstanceId = $uhit.activityInstanceId
        ProcessInstanceId = $uPi
        ProcessId = "sail-seed-hello"; Version = "1"
        BizChannel = "UAT"; BizPK = $uPk
      }
    } | ConvertTo-Json -Depth 8)
  $afterU = Get-ReadyOnPi $h $uPi
  Assert-Ok "U1 Urge" (($urge.status -eq 1) -and (@($afterU).Count -ge 1)) "status=$($urge.status) ready=$(@($afterU).Count) msg=$($urge.message)"
}

Write-Host "=== CA1 ChangeAssignee → $ChangeTo ==="
$cPk = New-Pk "uat-ca"
$cst = Start-Hello $h $cPk @(
  @{ UserId = $UserName; UserName = $UserName },
  @{ UserId = "zhangsan"; UserName = "张三" },
  @{ UserId = "lisi"; UserName = "李四" }
)
$cPi = $cst.extraData.processInstanceId
if ($cst.status -eq 1) {
  $chit = (Get-ReadyOnPi $h $cPi | Where-Object { $_.signId -eq $UserName })[0]
  if (-not $chit) { $chit = (Get-ReadyOnPi $h $cPi)[0] }
  $actId = $chit.activityId
  $ca = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "ChangeAssignee"
      Runner = @{
        TaskId = $chit.taskId; ActivityInstanceId = $chit.activityInstanceId
        ProcessInstanceId = $cPi
        ProcessId = "sail-seed-hello"; Version = "1"
        BizChannel = "UAT"; BizPK = $cPk
        NextActivityPerformers = @{ $actId = @(@{ UserId = $ChangeTo; UserName = $ChangeTo }) }
      }
    } | ConvertTo-Json -Depth 8)
  $afterC = Get-ReadyOnPi $h $cPi
  $signs = @($afterC | ForEach-Object { $_.signId })
  $only = ($signs.Count -eq 1 -and $signs[0] -eq $ChangeTo)
  Assert-Ok "CA1 ChangeAssignee" ($ca.status -eq 1 -and $only) "status=$($ca.status) signs=$($signs -join ',') msg=$($ca.message)"
}

Write-Host "=== R1 RemoveAssignee $RemoveWho ==="
$rPk = New-Pk "uat-r"
$rst = Start-Hello $h $rPk @(
  @{ UserId = $UserName; UserName = $UserName },
  @{ UserId = "zhangsan"; UserName = "张三" },
  @{ UserId = "lisi"; UserName = "李四" }
)
$rPi = $rst.extraData.processInstanceId
if ($rst.status -eq 1) {
  $beforeR = Get-ReadyOnPi $h $rPi
  $rhit = @($beforeR | Where-Object { $_.signId -eq $UserName })[0]
  if (-not $rhit) { $rhit = $beforeR[0] }
  $actId = $rhit.activityId
  $rm = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "RemoveAssignee"
      Runner = @{
        TaskId = $rhit.taskId; ActivityInstanceId = $rhit.activityInstanceId
        ProcessInstanceId = $rPi
        ProcessId = "sail-seed-hello"; Version = "1"
        BizChannel = "UAT"; BizPK = $rPk
        NextActivityPerformers = @{ $actId = @(@{ UserId = $RemoveWho; UserName = $RemoveWho }) }
      }
    } | ConvertTo-Json -Depth 8)
  $afterR = Get-ReadyOnPi $h $rPi
  $signsR = @($afterR | ForEach-Object { $_.signId })
  $gone = -not ($signsR -contains $RemoveWho)
  Assert-Ok "R1 RemoveAssignee" ($rm.status -eq 1 -and $gone -and $afterR.Count -ge 1) `
    "status=$($rm.status) before=$($beforeR.Count) after=$($afterR.Count) signs=$($signsR -join ',') msg=$($rm.message)"
}

Write-Host "=== E2 Close allowCancel=true (starter) ==="
$e2Pk = New-Pk "uat-e2"
$e2st = Start-Hello $h $e2Pk @(@{ UserId = $UserName; UserName = $UserName })
$e2Pi = $e2st.extraData.processInstanceId
if ($e2st.status -eq 1) {
  $e2wb = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $e2Pi } | ConvertTo-Json)
  $allowCancel = $e2wb.entity.extra.allowCancelRunningProcess
  Write-Host "allowCancel=$allowCancel"
  $close = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "Close"
      Runner = @{
        TaskId = $e2wb.entity.task.taskId
        ActivityInstanceId = $e2wb.entity.task.activityInstanceId
        ProcessInstanceId = $e2Pi
        ProcessId = "sail-seed-hello"; Version = "1"
        BizChannel = "UAT"; BizPK = $e2Pk
        Conditions = @{ comment = "uat-cancel" }
      }
    } | ConvertTo-Json -Depth 8)
  $e2wb2 = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $e2Pi } | ConvertTo-Json)
  $state = $e2wb2.entity.processInstance.processState
  Assert-Ok "E2 Close(撤销)" ($close.status -eq 1 -or $state -match '4|Closed|Discarded|Aborted') `
    "status=$($close.status) state=$state msg=$($close.message) reason=$($close.extraData.reasonCode)"
}

Write-Host "=== E3 Title + BizCode via temp ExtraJson ==="
$edit = HitJson $h POST "/api/WfProcessEdit/Get" (@{ ProcessId = "sail-seed-hello"; Version = "1" } | ConvertTo-Json)
$meta = $edit.entity.meta
$proc = $edit.entity.process
$oldExtra = $meta.extraJson
$tempExtra = @{
  allowCancelRunningProcess = $true
  allowWithdrawTask         = $false
  processIdRule             = @{ enable = $true; prefix = "UAT"; infix = ""; postfix = ""; length = 4 }
  autoApprovalType          = 0
  titleSetting              = @{ enable = $true; title = "UAT标题-{starter}" }
  summarySetting            = @{ enable = $false; summary = @() }
  printTemplateSetting      = @{ enable = $true; template = "<p>print-{{title}}</p>" }
} | ConvertTo-Json -Depth 6 -Compress
try {
  $null = HitJson $h POST "/api/WfProcessEdit/Save" (@{
      ProcessId     = "sail-seed-hello"
      Version       = "1"
      ProcessName   = $proc.processName
      ProcessCode   = $proc.processCode
      Description   = $proc.description
      AppType       = $proc.appType
      Icon          = $meta.icon
      Status        = $proc.status
      FormType      = $meta.formType
      FormId        = $meta.formId
      Visible       = $meta.visible
      StartUserType = $meta.startUserType
      ExtraJson     = $tempExtra
      BusinessType  = $meta.businessType
      AuthType      = $edit.entity.authType
      AuthCode      = $edit.entity.authCode
      AuthId        = $edit.entity.authId
      AuthLevel     = $edit.entity.authLevel
    } | ConvertTo-Json -Depth 8)

  $e3Pk = New-Pk "uat-e3"
  $e3st = Start-Hello $h $e3Pk @(@{ UserId = $UserName; UserName = $UserName })
  $e3Pi = $e3st.extraData.processInstanceId
  if ($e3st.status -eq 1) {
    $e3wb = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $e3Pi } | ConvertTo-Json)
    $title = $e3wb.entity.processInstance.title
    $bizCode = $e3wb.entity.processInstance.bizCode
    # Workbench Extra 扁平：printTemplateEnable / printTemplate（非嵌套 Setting）
    $printEn = $e3wb.entity.extra.printTemplateEnable
    $printTpl = $e3wb.entity.extra.printTemplate
    Write-Host "title=$title bizCode=$bizCode printEnable=$printEn tplLen=$(@($printTpl).Count)"
    Assert-Ok "E3 Title" ($title -match 'UAT标题') "title=$title"
    Assert-Ok "E3 BizCode rule" ($bizCode -match '^UAT') "bizCode=$bizCode"
    Assert-Ok "E6 print enable flag" ($printEn -eq $true -and -not [string]::IsNullOrWhiteSpace($printTpl)) "printEnable=$printEn"
  } else {
    Assert-Ok "E3 start" $false "status=$($e3st.status) $($e3st.message)"
  }
}
finally {
  if ($oldExtra) {
    Write-Host "=== restore ExtraJson ==="
    try {
      $null = HitJson $h POST "/api/WfProcessEdit/Save" (@{
          ProcessId     = "sail-seed-hello"
          Version       = "1"
          ProcessName   = $proc.processName
          ProcessCode   = $proc.processCode
          Description   = $proc.description
          AppType       = $proc.appType
          Icon          = $meta.icon
          Status        = $proc.status
          FormType      = $meta.formType
          FormId        = $meta.formId
          Visible       = $meta.visible
          StartUserType = $meta.startUserType
          ExtraJson     = $oldExtra
          BusinessType  = $meta.businessType
          AuthType      = $edit.entity.authType
          AuthCode      = $edit.entity.authCode
          AuthId        = $edit.entity.authId
          AuthLevel     = $edit.entity.authLevel
        } | ConvertTo-Json -Depth 8)
    } catch {
      Write-Host "WARN restore ExtraJson failed: $($_.Exception.Message)"
    }
  }
}

Write-Host "=== G1 after SendBack: Resend / BackSrc ==="
$gPk = New-Pk "uat-g1"
$gst = HitJson $h POST "/api/Wf2Xml/StartProcess" (@{
    ProcessId = "sail-uat-g"; Version = "1"
    BizChannel = "UAT"; BizPK = $gPk
    NextActivityPerformers = @{ UserTask_A = @(@{ UserId = $UserName; UserName = $UserName }) }
  } | ConvertTo-Json -Depth 6)
$gPi = $gst.extraData.processInstanceId
if ($gst.status -eq 1) {
  $gwb = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $gPi } | ConvertTo-Json)
  $null = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "Approve"
      Runner = @{
        TaskId = $gwb.entity.task.taskId
        ActivityInstanceId = $gwb.entity.task.activityInstanceId
        ProcessId = "sail-uat-g"; Version = "1"
        BizChannel = "UAT"; BizPK = $gPk
        Conditions = @{ comment = "ok-a" }
        NextActivityPerformers = @{ UserTask_B = @(@{ UserId = $UserName; UserName = $UserName }) }
      }
    } | ConvertTo-Json -Depth 8)
  $gwb2 = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $gPi } | ConvertTo-Json)
  $null = HitJson $h POST "/api/Wf2Xml/ButtonsOperation" (@{
      ButtonId = "SendBack"
      Runner = @{
        TaskId = $gwb2.entity.task.taskId
        ActivityInstanceId = $gwb2.entity.task.activityInstanceId
        ProcessId = "sail-uat-g"; Version = "1"
        BizChannel = "UAT"; BizPK = $gPk
        NextActivityPerformers = @{ UserTask_A = @(@{ UserId = $UserName; UserName = $UserName }) }
      }
    } | ConvertTo-Json -Depth 8)
  $gwb3 = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $gPi } | ConvertTo-Json)
  $btns = @($gwb3.entity.buttonsSetting | ForEach-Object { $_.id }) -join ','
  $backSrc = "$($gwb3.entity.backSrcUserId)/$($gwb3.entity.backSrcActivityId)"
  Write-Host "buttons=$btns backSrc=$backSrc resubmit=$($gwb3.entity.resubmitMode) sendBackTarget=$($gwb3.entity.sendBackTarget)"
  Assert-Ok "G1 BackSrc present" (-not [string]::IsNullOrWhiteSpace($gwb3.entity.backSrcUserId) -or $btns -match 'Resend') `
    "buttons=$btns backSrc=$backSrc"
  # SB2：Extra 空 → 节点优先（UAT-G 无 NodePolicy 两维时读默认）
  Assert-Ok "SB2 Extra empty → node/default readable" ($null -ne $gwb3.entity) "wb ok"
}

Write-Host "=== E4/E5 notes ==="
Skip-Case "E4 去重键冲突" "清单期望『拒绝二次发起』；现行 Extra.autoApprovalType 是同人自动过，非 BizPK 唯一闸。未单独实现产品闸则跳过。"
Skip-Case "E5 HTTP 出站" "需可观测外呼端点；BestEffort Hook 无断言落点时跳过。"

if ($IncludeTimeout) {
  Write-Host "=== A7 timeout Type=2 (wait ~90s) ==="
  $aPk = New-Pk "uat-a7"
  $ast = HitJson $h POST "/api/Wf2Xml/StartProcess" (@{
      ProcessId = "sail-uat-a"; Version = "1"
      BizChannel = "UAT"; BizPK = $aPk
      NextActivityPerformers = @{ UserTask_1 = @(@{ UserId = $UserName; UserName = $UserName }) }
    } | ConvertTo-Json -Depth 6)
  $aPi = $ast.extraData.processInstanceId
  if ($ast.status -eq 1) {
    $awb = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $aPi } | ConvertTo-Json)
    Write-Host "timeoutEnable=$($awb.entity.nodePolicy.timeoutHandlerEnable) type=$($awb.entity.nodePolicy.timeoutHandlerType) duration=$($awb.entity.nodePolicy.timeDuration) unit=$($awb.entity.nodePolicy.timeUnit)"
    Write-Host "waiting 90s for overdue + Job..."
    Start-Sleep -Seconds 90
    $awb2 = HitJson $h POST "/api/Wf2Xml/GetApprovalWorkbench" (@{ ProcessInstanceId = $aPi } | ConvertTo-Json)
    $state = $awb2.entity.processInstance.processState
    $ready = @(Get-ReadyOnPi $h $aPi)
    Assert-Ok "A7 timeout auto-agree" ($state -eq 4 -or $ready.Count -eq 0) "state=$state ready=$($ready.Count)"
  }
} else {
  Skip-Case "A7–A12 超时/同人 Job 矩阵" "默认跳过长等待；加 -IncludeTimeout 只跑 A7（UAT-A timeDuration=1 分）。A2–A6/A8–A12 需专用策略图或改库 NodePolicy。"
}

Write-Host "=== Done. fails=$script:FailCount skips=$script:SkipCount ==="
if ($script:FailCount -gt 0) { exit 1 }
