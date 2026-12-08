# Runs only when the user presses a button, elevated. Arguments: base64 JSON.
#   on    - install/refresh protection; takes over older kill switches without a gap
#   off   - remove protection, restore the firewall from the journal
#   panic - off + remove every older kill switch and open outbound traffic
# The app reads the firewall itself and passes rule ids (ours, old, enable): this script only writes.
# Other programs' allow rules are never switched off: one guard block rule beats them all.
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$p = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('__ARGS__')) | ConvertFrom-Json
$g = $p.group; $key = $p.key; $st = @{ PolicyStore = 'PersistentStore' }
$profiles = 'Domain','Private','Public'
# Step timings go to stdout as T|step|ms; the app writes them to timing.log.
$sw = [Diagnostics.Stopwatch]::StartNew()
function Mark($n) { "T|$n|$($sw.ElapsedMilliseconds)"; $sw.Restart() }

function Get-Journal { if (Test-Path $key) { $j = (Get-ItemProperty -LiteralPath $key).Journal; if ($j) { $j | ConvertFrom-Json } } }
function Save-Journal($j) {
  New-Item -Path $key -Force | Out-Null
  New-ItemProperty -Path $key -Name Journal -Value ($j | ConvertTo-Json -Depth 5 -Compress) -PropertyType String -Force | Out-Null
}
function Ids($x) { @(@($x) | Where-Object { $_ } | ForEach-Object { [string]$_ }) }

$ours = Ids $p.ours; $old = Ids $p.old; $enable = Ids $p.enable
$j = Get-Journal
Mark 'read'

if ($p.action -eq 'on') {
  $stamp = [DateTime]::UtcNow.ToString('yyyyMMddHHmmss')
  $pre = @(Get-NetFirewallProfile @st | ForEach-Object { @{ name = [string]$_.Name; enabled = [string]$_.Enabled; outbound = [string]$_.DefaultOutboundAction } })
  $created = @(); $newJournal = -not $j; $step = 'rules'
  try {
    # 1) our allow rules first - nothing is ever blocked that should pass
    foreach ($r in $p.rules) {
      $step = "rule $($r.Id)"
      $a = @{ PolicyStore = 'PersistentStore'; Group = $g; Name = "$g-$($r.Id)-$stamp"; DisplayName = "Happ Kill Switch: $($r.Id)"; Direction = 'Outbound'; Action = 'Allow'; Profile = 'Any' }
      if ($r.Interface) { $a.InterfaceAlias = $r.Interface }
      if ($r.Program)   { $a.Program = $r.Program }
      if ($r.Remote)    { $a.RemoteAddress = $r.Remote }
      if ($r.Protocol)  { $a.Protocol = $(if ($r.Protocol -eq 'icmpv6') { 'ICMPv6' } else { $r.Protocol.ToUpper() }) }
      if ($r.Port)      { $a.RemotePort = $r.Port }
      if ($r.LocalPort) { $a.LocalPort = $r.LocalPort }
      $created += New-NetFirewallRule @a
    }
    # 2) the guard: block everything except the tunnel, the servers and DHCP broadcast
    $step = 'guard'
    $a = @{ PolicyStore = 'PersistentStore'; Group = $g; Name = "$g-guard-$stamp"; DisplayName = 'Happ Kill Switch: guard'; Direction = 'Outbound'; Action = 'Block'; Profile = 'Any'
            RemoteAddress = @(Ids $p.guard.remote) }
    if ($p.guard.local) { $a.LocalAddress = @(Ids $p.guard.local) }
    $created += New-NetFirewallRule @a
    Mark 'create rules'; $step = 'journal'
    # 3) journal: how to give the user a normal internet back later
    if ($newJournal) {
      $outb = @{}
      foreach ($x in $pre) {
        # An older kill switch left Block behind: the real original is Allow.
        $outb[$x.name] = $(if ($old.Count -and $x.outbound -eq 'Block') { 'Allow' } else { $x.outbound })
      }
      $j = @{ rules = @(Ids $p.imported | Sort-Object -Unique); outbound = $outb; tookOver = @(Ids $p.oldGroups) }
    } else {
      $j.rules = @(@(Ids $j.rules) + @(Ids $p.imported) | Sort-Object -Unique)
    }
    if ($j -is [hashtable]) { $j.tunnel = $p.tunnel; $j.endpoints = @($p.endpoints); $j.tunnelAddrs = @(Ids $p.tunnelAddrs) }
    else {
      $j | Add-Member -NotePropertyName tunnel -NotePropertyValue $p.tunnel -Force
      $j | Add-Member -NotePropertyName endpoints -NotePropertyValue @($p.endpoints) -Force
      $j | Add-Member -NotePropertyName tunnelAddrs -NotePropertyValue @(Ids $p.tunnelAddrs) -Force
    }
    $step = 'save journal'; Save-Journal $j; Mark 'journal'
    # 4) block by default as well
    $step = 'block'; Set-NetFirewallProfile @st -Profile $profiles -Enabled True -DefaultOutboundAction Block; Mark 'block'
    # 5) only now drop the previous generation: ours and every older kill switch
    $step = 'remove previous rules'
    if ($ours.Count) { Remove-NetFirewallRule @st -Name $ours -ErrorAction SilentlyContinue }
    if ($old.Count)  { Remove-NetFirewallRule @st -Name $old -ErrorAction SilentlyContinue }
    Mark "remove $($ours.Count + $old.Count)"
    $step = 'verify'; $live = @(Get-NetFirewallRule -PolicyStore ActiveStore -Group $g | Where-Object Enabled -eq 'True').Count
    $want = @($p.rules).Count + 1
    if ($live -ne $want) { throw "rules active: $live / $want" }
    Mark 'verify'
    'ON'
  } catch {
    $why = "[$step] " + $_.Exception.Message
    # Roll back to exactly what was there a moment ago (old kill switch included).
    # Every rollback step runs even if another one fails; the first reason is kept.
    foreach ($c in $created) { try { $c | Remove-NetFirewallRule -ErrorAction Stop } catch { $why += ' | undo rule: ' + $_.Exception.Message } }
    foreach ($x in $pre) { try { Set-NetFirewallProfile @st -Profile $x.name -Enabled $x.enabled -DefaultOutboundAction $x.outbound } catch { $why += ' | undo profile: ' + $_.Exception.Message } }
    if ($newJournal -and (Test-Path $key)) { try { Remove-Item -LiteralPath $key -Recurse } catch { $why += ' | undo journal: ' + $_.Exception.Message } }
    throw "ROLLBACK|$why"
  }
}
elseif ($p.action -eq 'off' -or $p.action -eq 'panic') {
  # Missing ids (deleted meanwhile) must never keep the internet closed: ignore them.
  if ($ours.Count) { Remove-NetFirewallRule @st -Name $ours -ErrorAction SilentlyContinue }
  if ($p.action -eq 'panic' -and $old.Count) { Remove-NetFirewallRule @st -Name $old -ErrorAction SilentlyContinue }
  Mark 'remove'
  foreach ($pr in $profiles) {
    $o = 'Allow'
    if ($j -and $j.outbound.$pr) { $o = $j.outbound.$pr }
    Set-NetFirewallProfile @st -Profile $pr -Enabled True -DefaultOutboundAction $o
  }
  Mark 'profiles'
  # Only rules that are really off; after this version's own On there are none.
  if ($enable.Count) { Enable-NetFirewallRule @st -Name $enable -ErrorAction SilentlyContinue }
  Mark "enable $($enable.Count)"
  if (Test-Path $key) { Remove-Item -LiteralPath $key -Recurse }
  'OFF'
}
else { throw 'unknown action' }
