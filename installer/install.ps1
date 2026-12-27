# Puts the Audi RS6-R ABT into the VODKA folder as a car of its own; the V-STR stays. Game files are only read, never changed.
# HarvinoiiD's car is not in this download: you get it from its own page, and this makes the GTA VI car out of it on your PC.
param([string]$Vodka,[string]$Game,[string]$Car,[switch]$Remove,[switch]$Quiet,[string]$CarloaderZip,[switch]$GetCarloader,[switch]$Test)
$ErrorActionPreference='Stop'
$here=$PSScriptRoot; $root=Split-Path $here; $files=Join-Path $root 'files'
$pack=Get-Content (Join-Path $here 'car.json') -Raw | ConvertFrom-Json
function Stop-Here($t){Write-Host ''; Write-Host "STOPPED: $t" -ForegroundColor Red; exit 1}
trap {Write-Host ''; Write-Host "STOPPED: $_" -ForegroundColor Red; exit 1}
function Get-Sha($p){if(Test-Path -LiteralPath $p -PathType Leaf){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLower()}else{''}}
function Get-BytesSha([byte[]]$b){$s=[Security.Cryptography.SHA256]::Create(); ([BitConverter]::ToString($s.ComputeHash($b)) -replace '-','').ToLower()}
function Select-Folder($t){if($Quiet){return ''}; Add-Type -AssemblyName System.Windows.Forms; $d=New-Object Windows.Forms.FolderBrowserDialog; $d.Description=$t; if($d.ShowDialog() -eq 'OK'){$d.SelectedPath}else{''}}
if(-not [Environment]::Is64BitProcess){Stop-Here 'This needs the normal 64-bit PowerShell. Start it with INSTALL.cmd.'}

# 1. the VODKA folder
if(-not $Vodka){
  $found=@('VODKA-Continued','VODKA' | ForEach-Object {Join-Path $env:LOCALAPPDATA $_} | Where-Object {Test-Path (Join-Path $_ 'mods')})
  if($found.Count -eq 1){$Vodka=$found[0]}
  elseif($found.Count -gt 1 -and -not $Quiet){
    Write-Host 'Which one do you play with?'; for($i=0;$i -lt $found.Count;$i++){Write-Host "  $($i+1). $($found[$i])"}
    $n=Read-Host 'Type the number'; if($n -match '^\d+$' -and [int]$n -ge 1 -and [int]$n -le $found.Count){$Vodka=$found[[int]$n-1]}
  } else {$Vodka=Select-Folder 'Choose your VODKA folder (the one with "mods" in it)'}
}
if(-not $Vodka -or -not (Test-Path (Join-Path $Vodka 'mods'))){Stop-Here 'No VODKA folder with "mods" in it was chosen.'}
$Vodka=(Resolve-Path -LiteralPath $Vodka).Path.TrimEnd('\')
Write-Host "VODKA folder: $Vodka"
if(-not $Test -and (Get-Process | Where-Object {$_.ProcessName -match '^(vodka|larp|game_scarlett_master)'})){Stop-Here 'Close the game and the launcher first, then run this again.'}

$store=Join-Path $Vodka "car-backups\$($pack.id)"; $list=Join-Path $store 'installed.json'
$new=Join-Path $Vodka 'mods\carloader\new'
# changes single lines of a text file, only where the known line is still there exactly once; -Back takes them out again
function Edit-Lines($e,[switch]$Back){
  $p=Join-Path $Vodka $e.file; if(-not (Test-Path -LiteralPath $p)){return $false}
  $enc=New-Object Text.UTF8Encoding $false; $raw=[IO.File]::ReadAllText($p,$enc); $nl=if($raw.Contains("`r`n")){"`r`n"}else{"`n"}; $s="`n"+$raw.Replace("`r`n","`n")+"`n"; $all=$true
  foreach($l in $e.lines){
    $a="`n"+$l[0]+"`n"; $b="`n"+(@($l[1]) -join "`n")+"`n"; if($Back){$a,$b=$b,$a}
    if($s.Contains($b) -and ($b.Length -gt $a.Length -or -not $s.Contains($a))){continue}   # already so
    $i=$s.IndexOf($a,[StringComparison]::Ordinal); if($i -lt 0 -or $s.IndexOf($a,$i+1,[StringComparison]::Ordinal) -ge 0){$all=$false; continue}
    $s=$s.Substring(0,$i)+$b+$s.Substring($i+$a.Length)
  }
  $out=$s.Substring(1,$s.Length-2).Replace("`n",$nl); if($out -cne $raw){[IO.File]::WriteAllText("$p.new",$out,$enc); Move-Item -LiteralPath "$p.new" $p -Force}
  $all
}
function Read-Game($archive,$pieces){
  $ms=New-Object IO.MemoryStream; $f=[IO.File]::Open((Join-Path $Game $archive),'Open','Read','ReadWrite')
  try{ foreach($p in $pieces){
    $b=New-Object byte[] ([int]$p[1]); [void]$f.Seek([long]$p[0],'Begin'); $n=0; while($n -lt $b.Length){$r=$f.Read($b,$n,$b.Length-$n); if($r -le 0){break}; $n+=$r}
    if($p[2]){try{$z=New-Object IO.Compression.DeflateStream((New-Object IO.MemoryStream($b,2,($b.Length-2))),[IO.Compression.CompressionMode]::Decompress); $z.CopyTo($ms); $z.Dispose()}catch{$ms.SetLength(0);break}}else{$ms.Write($b,0,$b.Length)}
  }} finally{$f.Dispose()}
  ,$ms.ToArray()
}

if($Remove){
  if(-not (Test-Path $list)){Stop-Here "The $($pack.name) was not installed with this installer here."}
  Write-Host ''; Write-Host 'READ THIS FIRST' -ForegroundColor Yellow
  Write-Host 'A save that still has an RS6 in it (in a garage, in storage or parked) may stop loading once the car is gone.'
  Write-Host 'Sell or delete every RS6 in the game first, save, and close the game. A copy of your save is a good idea too.'
  if(-not $Quiet){if((Read-Host 'Type REMOVE if you have done that, anything else stops here') -cne 'REMOVE'){Stop-Here 'Nothing was removed.'}}
  if(Test-Path $new){
    $known=@(Get-Content $list -Raw | ConvertFrom-Json | ForEach-Object {$_} | ForEach-Object {$_.file})
    $foreign=@(Get-ChildItem $new -Recurse -File | Where-Object {$known -notcontains $_.FullName.Substring($Vodka.Length+1).Replace('\','/')})
    if($foreign){Stop-Here ("Another car was added since, and it shares its lists with this one. Take that car out first. Found:`n  "+(($foreign | ForEach-Object {$_.FullName}) -join "`n  "))}
  }
  foreach($e in $pack.edits){if((Test-Path (Join-Path $Vodka $e.file)) -and -not (Edit-Lines $e -Back)){Write-Host "Note: the RS6 line could not be taken out of $($e.file)"}}
  foreach($x in @(Get-Content $list -Raw | ConvertFrom-Json | ForEach-Object {$_})){
    $t=Join-Path $Vodka $x.file; $b=Join-Path $store "before\$($x.file)"
    if((Get-Sha $t) -ne $x.sha -and (Test-Path $t)){Write-Host "left alone, it was changed since: $($x.file)"; continue}
    if(Test-Path $b){New-Item -ItemType Directory -Force (Split-Path $t) | Out-Null; Move-Item -LiteralPath $b $t -Force}
    elseif(Test-Path $t){Remove-Item -LiteralPath $t}
    $d=Split-Path $t; while($d.Length -gt $Vodka.Length+5 -and (Test-Path $d) -and -not (Get-ChildItem $d -Force)){Remove-Item $d; $d=Split-Path $d}
  }
  Remove-Item $list; Write-Host "The $($pack.name) is removed." -ForegroundColor Green
  exit 0
}

# 2. what has to be there
if(-not (Test-Path (Join-Path $Vodka 'vise_core.dll'))){Stop-Here 'VISE is not installed in that folder. Get it from https://github.com/letilav0/VISE and run this again.'}
$rims='rim_highend_029.zdr','rim_highend_029_hi.zdr','rim_highend_029_mid.zdr'
$mine=@($pack.files | ForEach-Object {$_.file})+@($pack.parts | ForEach-Object {$_.file})+@('','_hi','_mid' | ForEach-Object {"mods/carloader/new/rs6r/rs6r$_.zft"})+@($rims | ForEach-Object {"mods/stream/rs6_rims/$_"})
if(Test-Path $new){
  $foreign=@(if(Test-Path $list){Get-ChildItem $new -Recurse -File | Where-Object {$mine -notcontains $_.FullName.Substring($Vodka.Length+1).Replace('\','/')}}else{Get-ChildItem $new -Force})
  if($foreign){Stop-Here ("You already have other cars added with Carloader / Czft (my separate BMWs count too). This beta cannot share the game's car list with them yet, so nothing was changed. Found:`n  "+(($foreign | ForEach-Object {$_.FullName}) -join "`n  "))}
}
$clash=@(Get-ChildItem (Join-Path $Vodka 'mods\stream') -Recurse -File -ErrorAction SilentlyContinue | Where-Object {$rims -contains $_.Name -and $mine -notcontains $_.FullName.Substring($Vodka.Length+1).Replace('\','/')})
if($clash){Stop-Here ("Another mod already changes the same wheel. Take it out first:`n  "+(($clash | ForEach-Object {$_.FullName}) -join "`n  "))}

# 3. HarvinoiiD's car: next to INSTALL.cmd, in Downloads, or chosen by hand
if(-not $Car){
  $dl=''; try{$dl=(New-Object -ComObject Shell.Application).Namespace('shell:Downloads').Self.Path}catch{}
  $look=@($root,$dl | Where-Object {$_ -and (Test-Path -LiteralPath $_)})
  $Car=$look | ForEach-Object {Get-ChildItem -LiteralPath $_ -File -ErrorAction SilentlyContinue} | Where-Object {$_.Name -eq 'dlc.rpf' -or ($_.Name -match 'rs6-?r.*abt|rs6.*c8.*abt' -and $_.Extension -in '.rar','.zip','.7z')} | Select-Object -First 1 -ExpandProperty FullName
  if(-not $Car){$Car=$look | ForEach-Object {Get-ChildItem -LiteralPath $_ -Directory -ErrorAction SilentlyContinue} | Where-Object {$_.Name -match 'rs6'} | ForEach-Object {Get-ChildItem -LiteralPath $_.FullName -Recurse -Filter dlc.rpf -ErrorAction SilentlyContinue} | Select-Object -First 1 -ExpandProperty FullName}
  if(-not $Car -and -not $Quiet){
    Write-Host ''; Write-Host "HarvinoiiD's Audi RS6-R ABT (version $($pack.source.version), for GTA V) was not found next to INSTALL.cmd or in Downloads."
    Write-Host "Get it from: $($pack.source.page)"; Write-Host 'If you have it already, choose the downloaded file now.'
    Add-Type -AssemblyName System.Windows.Forms; $d=New-Object Windows.Forms.OpenFileDialog; $d.Title="HarvinoiiD's download"; $d.Filter='The download or dlc.rpf|*.rar;*.zip;*.7z;*.rpf|All files|*.*'; if($d.ShowDialog() -eq 'OK'){$Car=$d.FileName}
  }
}
if(-not $Car -or -not (Test-Path -LiteralPath $Car)){Stop-Here "HarvinoiiD's car is needed. Download version $($pack.source.version) from $($pack.source.page), put it next to INSTALL.cmd and run this again."}
$Car=(Resolve-Path -LiteralPath $Car).Path; Write-Host "HarvinoiiD's car: $Car"

# 4. the game folder (only read)
$isGame={param($p) $p -and (Test-Path (Join-Path $p 'packs.rpf')) -and (Test-Path (Join-Path $p 'levels.rpf'))}
if($Game -and -not (& $isGame $Game)){$Game=Join-Path $Game 'game'}
if(-not $Game){
  $try=@($env:VISE_GAME_DIR); foreach($d in (Get-PSDrive -PSProvider FileSystem).Root){foreach($s in 'Games\Grand Theft Auto VI','Grand Theft Auto VI','XboxGames\Grand Theft Auto VI','GTA VI','Games\GTA VI','GTA6','Games\GTA6'){$try+="$d$s\game";$try+="$d$s\Content";$try+="$d$s"}}
  $Game=$try | Where-Object {& $isGame $_} | Select-Object -First 1
  if(-not $Game){$Game=Select-Folder 'Choose your GTA VI game folder (the one with packs.rpf and levels.rpf in it)'; if($Game -and -not (& $isGame $Game)){$Game=Join-Path $Game 'game'}}
}
if(-not (& $isGame $Game)){Stop-Here 'The GTA VI folder with packs.rpf and levels.rpf in it was not found.'}
Write-Host "Game folder:  $Game (only read, nothing in it is changed)"

$tmp=Join-Path ([IO.Path]::GetTempPath()) ("car-"+[guid]::NewGuid().ToString('N')); New-Item -ItemType Directory $tmp | Out-Null; $wrote=@(); $ok=$false; $listed=$true
try{
  $todo=@()
  foreach($x in $pack.files){
    $p=Join-Path $files $x.file; if((Get-Sha $p) -ne $x.sha){Stop-Here "A file of this download is missing or damaged: $($x.file). Download it again."}
    $todo+=[pscustomobject]@{file=$x.file;from=$p;sha=$x.sha}
  }
  # 5. Carloader by Lqpv is not part of this download (its licence does not allow that): it comes from its own page
  $l=$pack.loader; $have=Get-Sha (Join-Path $Vodka $l.file)
  if($have -and $have -ne $l.sha){Stop-Here "You have another version of Carloader than this mod was made for. It needs the one from Czft v1.7.0: $($l.page)"}
  if(-not $have){
    if(-not $CarloaderZip){
      Write-Host ''; Write-Host 'This mod needs Carloader, made by Lqpv. It is part of Czft: free for personal use, not to be passed on.'
      Write-Host "Its page: $($l.page)"
      if(-not $GetCarloader -and ($Quiet -or (Read-Host 'Download it from there now? Type Y for yes') -notmatch '^[yY]')){Stop-Here 'Carloader is needed. Nothing was changed.'}
      $CarloaderZip=Join-Path $tmp 'czft.zip'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; $ProgressPreference='SilentlyContinue'
      try{Invoke-WebRequest -UseBasicParsing $l.url -OutFile $CarloaderZip}catch{Stop-Here "Carloader could not be downloaded ($($_.Exception.Message)). Nothing was changed."}
    }
    if((Get-Sha $CarloaderZip) -ne $l.zip){Stop-Here 'The Carloader download is not the official Czft v1.7.0 file. Nothing was changed.'}
    Add-Type -AssemblyName System.IO.Compression.FileSystem; $z=[IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $CarloaderZip).Path); $dll=Join-Path $tmp 'carloader.dll'
    try{[IO.Compression.ZipFileExtensions]::ExtractToFile(($z.Entries | Where-Object {$_.FullName -eq 'Czft/carloader.dll'}),$dll)}finally{$z.Dispose()}
    if((Get-Sha $dll) -ne $l.sha){Stop-Here 'Carloader in that file is not the expected one. Nothing was changed.'}
    $todo+=[pscustomobject]@{file=$l.file;from=$dll;sha=$l.sha}
  } elseif((Test-Path $list) -and @(Get-Content $list -Raw | ConvertFrom-Json | ForEach-Object {$_} | ForEach-Object {$_.file}) -contains $l.file){$todo+=[pscustomobject]@{file=$l.file;from=(Join-Path $Vodka $l.file);sha=$l.sha}}
  # its own car list opens with F4 like Kerosene's menu, so it is switched off unless you already have settings for it
  $m=Join-Path $Vodka 'mods\carloader\menu.txt'; $q=Join-Path $tmp 'menu.txt'; [IO.File]::WriteAllText($q,"off`n")
  if(-not (Test-Path $m) -or (Get-Sha $m) -eq (Get-Sha $q)){$todo+=[pscustomobject]@{file='mods/carloader/menu.txt';from=$q;sha=(Get-Sha $q)}}

  # 6. the lists: the game's own, with the RS6 added
  Write-Host 'Reading your game files...'
  if(-not ('CarParts' -as [type])){Add-Type -TypeDefinition 'using System;using System.IO;using System.IO.Compression;public static class CarParts{public static byte[] Build(byte[] s,byte[] b){if(b.Length<6||b[0]!=67||b[1]!=80||b[2]!=68||b[3]!=49)throw new Exception("damaged part");var m=new MemoryStream();using(var z=new DeflateStream(new MemoryStream(b,6,b.Length-6),CompressionMode.Decompress))z.CopyTo(m);var r=m.ToArray();int n=BitConverter.ToInt32(r,0),k=BitConverter.ToInt32(r,4);var o=new byte[n];for(int i=0;i<k;i++)Buffer.BlockCopy(s,BitConverter.ToInt32(r,12+12*i),o,BitConverter.ToInt32(r,8+12*i),BitConverter.ToInt32(r,16+12*i));int q=8+12*k;for(int i=0;i<n;i++)o[i]=(byte)(o[i]+r[q+i]);return o;}}'}
  function Get-Piece($x){
    $s=Read-Game $x.archive $x.parts; if(-not (Get-BytesSha $s).StartsWith($x.old)){Stop-Here "Your game is another version than this mod was made for ($($pack.gameVersion)). Nothing was changed."}
    if(-not $x.patch){return ,$s}
    $q=Join-Path $here "parts\$($x.patch)"; if(-not (Test-Path -LiteralPath $q)){Stop-Here "A file of this download is missing: $($x.patch). Download it again."}
    $d=[CarParts]::Build($s,[IO.File]::ReadAllBytes($q)); if((Get-BytesSha $d) -ne $x.sha){Stop-Here "A file of this download is damaged: $($x.patch). Download it again."}
    ,$d
  }
  function Add-Todo($file,[byte[]]$d){$p=Join-Path $tmp ([IO.Path]::GetRandomFileName()); [IO.File]::WriteAllBytes($p,$d); [pscustomobject]@{file=$file;from=$p;sha=(Get-BytesSha $d)}}
  foreach($x in $pack.parts){$todo+=Add-Todo $x.file (Get-Piece $x)}
  $in=New-Object 'Collections.Generic.Dictionary[string,byte[]]'; foreach($x in $pack.game){$in[$x.key]=[byte[]](Get-Piece $x)}

  # 7. the car itself, made here from HarvinoiiD's file with the C# compiler that is part of Windows
  Write-Host "Making the GTA VI car out of HarvinoiiD's car, this takes up to a minute..."
  $src=$Car
  if([IO.Path]::GetExtension($Car) -match '^\.(rar|zip|7z)$'){
    $src=Join-Path $tmp 'car'; New-Item -ItemType Directory $src | Out-Null; $tar=Join-Path $env:SystemRoot 'System32\tar.exe'
    if(Test-Path $tar){$ErrorActionPreference='Continue'; & $tar -xf $Car -C $src 2>&1 | Out-Null; $ErrorActionPreference='Stop'}
    if(-not (Get-ChildItem $src -Recurse -Filter dlc.rpf)){Stop-Here "Windows could not unpack $(Split-Path $Car -Leaf). Unpack it yourself (7-Zip or WinRAR), put its dlc.rpf next to INSTALL.cmd and run this again. Nothing was changed."}
  }
  $c=New-Object CodeDom.Compiler.CompilerParameters; $c.CompilerOptions='/optimize /platform:x64'; $c.GenerateInMemory=$true; $c.WarningLevel=0
  'System.dll','System.Core.dll','System.Drawing.dll','System.Web.Extensions.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll' | ForEach-Object {[void]$c.ReferencedAssemblies.Add($_)}
  Add-Type -Path (Get-ChildItem (Join-Path $here 'converter') -Filter *.cs).FullName -CompilerParameters $c
  $sha=New-Object 'Collections.Generic.Dictionary[string,string]'; $pack.source.sha.PSObject.Properties | ForEach-Object {$sha[$_.Name]=$_.Value}
  $log=Join-Path ([IO.Path]::GetTempPath()) "rs6-install-log-$PID.txt"
  try{$made=[LckCarMaker.Rs6]::Make($src,$in,[int[]]$pack.rimVirt,$sha,$log)}
  catch{$e=$_.Exception; while($e.InnerException){$e=$e.InnerException}; Stop-Here "$($e.Message). Nothing was changed. (Details: $log)"}
  foreach($k in $made.Keys){$todo+=Add-Todo $(if($k -like 'rim*'){"mods/stream/rs6_rims/rim_highend_029$($k.Substring(3)).zdr"}else{"mods/carloader/new/rs6r/rs6r$k.zft"}) $made[$k]}

  # 8. copy, keeping whatever was there
  $first=-not (Test-Path $list); $done=@()
  foreach($x in $todo){
    $t=Join-Path $Vodka $x.file; $was=Get-Sha $t
    if($was -ne $x.sha){
      $b=Join-Path $store "before\$($x.file)"; if($was -and $first -and -not (Test-Path $b)){New-Item -ItemType Directory -Force (Split-Path $b) | Out-Null; Copy-Item -LiteralPath $t $b}
      New-Item -ItemType Directory -Force (Split-Path $t) | Out-Null; if($first -and -not $was){$wrote+=$t}
      Copy-Item -LiteralPath $x.from "$t.new" -Force; if((Get-Sha "$t.new") -ne $x.sha){throw "Copying failed: $($x.file)"}; Move-Item -LiteralPath "$t.new" $t -Force
    }
    $done+=[pscustomobject]@{file=$x.file;sha=$x.sha}
  }
  New-Item -ItemType Directory -Force $store | Out-Null; ConvertTo-Json @($done) | Set-Content $list -Encoding ASCII; $ok=$true
  foreach($e in $pack.edits){if(-not (Test-Path (Join-Path $Vodka $e.file))){$listed=$false;continue}; if(-not (Edit-Lines $e)){$listed=$false; Write-Host "Note: your Kerosene has another list than expected, so the RS6 is not in $($e.file)." -ForegroundColor Yellow}}
} finally{
  if(-not $ok){foreach($t in $wrote){Remove-Item -LiteralPath $t,"$t.new" -Force -ErrorAction SilentlyContinue; $d=Split-Path $t; while($d.Length -gt $Vodka.Length+5 -and (Test-Path $d) -and -not (Get-ChildItem $d -Force)){Remove-Item $d; $d=Split-Path $d}}}   # half an install is worse than none
  Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Host ''; Write-Host 'Done. The Audi RS6-R ABT is in your game as a car of its own.' -ForegroundColor Green
if($listed){Write-Host 'In Kerosene it is under Coupes & Sedans.'}else{Write-Host 'It could not be added to a Kerosene menu. Its vehicle name for spawning is: rs6r'}
Write-Host 'Do not just delete the files later: use UNINSTALL.cmd and read what it says first, or a save with an RS6 in it may not load.'
