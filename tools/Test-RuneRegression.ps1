# Run each game version in a fresh pwsh process after building Debug. Uses isolated models, never a save file.
param([ValidateSet("111","115")][string]$version='115')
Push-Location (Join-Path $PSScriptRoot "../..")
try {
$ErrorActionPreference='Stop'
function Load-LibraryFile($path) { [Reflection.Assembly]::LoadFrom((Resolve-Path $path).Path) }
function New-BlankModel($type){[Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($type)}
$dep="refs/beta-v0.$version.0"
$install=([xml](Get-Content MedievalHextech/local.props -Raw)).Project.PropertyGroup.Sts2Path
$steamApps=Split-Path (Split-Path $install)
$gameDir=Join-Path $install 'data_sts2_windows_x86_64'
$null=Load-LibraryFile "$dep/GodotSharp.dll"
$null=Load-LibraryFile "$gameDir/Sentry.Godot.dll"
$null=Load-LibraryFile "$gameDir/Sentry.dll"
$null=Load-LibraryFile "$dep/0Harmony.dll"
$game=Load-LibraryFile "$dep/sts2.dll"
$lib=Load-LibraryFile "$steamApps/workshop/content/2868840/3737335127/BaseLib/BaseLib.dll"
$main=Load-LibraryFile 'StS2Mod-beta/.godot/mono/temp/bin/Debug/StS2Mod.dll'
$ext=Load-LibraryFile 'MedievalHextech/.godot/mono/temp/bin/Debug/MedievalHextech.dll'
$stoneType=$main.GetType('StS2Mod.ScholarCode.Cards.MagicStone',$true)
$rune=$ext.GetType('MedievalHextech.Characters.Scholar.Silver.MhtUpgradeMagicStone',$true)
$playerType=$game.GetType('MegaCrit.Sts2.Core.Entities.Players.Player',$true)
$card=$game.GetType('MegaCrit.Sts2.Core.Models.CardModel',$true)
$model=$card.BaseType
$stone=New-BlankModel $stoneType
$player=New-BlankModel $playerType
$rl=$playerType.GetField('_relics','NonPublic,Instance')
$list=[Activator]::CreateInstance($rl.FieldType)
$rl.SetValue($player,$list)
$has=$rune.GetMethod('HasUpgrade',[Reflection.BindingFlags]'NonPublic,Static')
if($has.Invoke($null,@($stone))){throw 'canonical'}
$model.GetField('<IsMutable>k__BackingField','NonPublic,Instance').SetValue($stone,$true)
$card.GetField('_owner','NonPublic,Instance').SetValue($stone,$player)
$card.GetField('_currentUpgradeLevel','NonPublic,Instance').SetValue($stone,1)
$weak=$rune.GetNestedType('HoardWeakPatch','NonPublic').GetMethod('Prefix',[Reflection.BindingFlags]'NonPublic,Static')
if(!$weak.Invoke($null,@($stone,$null,$null))){throw 'plain stone'}
$list.Add((New-BlankModel $ext.GetType('MedievalHextech.Characters.Thief.Silver.MhtPhantomThief',$true)))
if(!$weak.Invoke($null,@($stone,$null,$null))){throw 'unrelated rune intercepted hoard'}
$list.Add((New-BlankModel $rune))
if($weak.Invoke($null,@($stone,$null,$null))){throw 'active rune did not intercept hoard'}
if(!$has.Invoke($null,@($stone))){throw 'missing rune'}
'Stone holder checks pass'
$blade=$ext.GetType('MedievalHextech.Characters.Paladin.Prismatic.MhtMyBladeShield',$true)
$multiplier=$blade.GetMethod('MissingMultiplier',[Reflection.BindingFlags]'NonPublic,Static')
$breakthrough=New-BlankModel $main.GetType('StS2Mod.PaladinCode.Cards.PaladinBreakthrough',$true)
foreach($source in @($stone,$breakthrough)){
    $rate=if([object]::ReferenceEquals($source,$breakthrough)){0.2d}else{0.1d}
    foreach($layers in -3,0,1,3,5){
        $got=$multiplier.Invoke($null,@([decimal]$layers,$source))
        if($layers -le 0){
            if($null -ne $got){throw 'Blade Shield duplicated native Glory'}
        }elseif($got -ne (1+$layers*$rate)){throw "Blade Shield Glory multiplier $got for $layers rate $rate"}
    }
}
'Blade Shield multiplier checks pass'
$openingRunes=@($ext.GetTypes() | Where-Object { $_.Name -match '^Mht(Upgrade(AllKnowing|Divine|Shadow|Ensemble|Plague)Form|BelieveInLight)$' })
if($openingRunes.Count -ne 6){throw 'Missing opening rune'}
foreach($type in $openingRunes){
    $flags=[Reflection.BindingFlags]'NonPublic,Instance'
    if($type.GetMethod('OnPlayerTurnStartLate',$flags).DeclaringType.Name -eq 'MhtRuneBase' -or
       $type.GetMethod('OnPlayerTurnStart',$flags).DeclaringType.Name -ne 'MhtRuneBase'){
        throw "Unexpected opening timing for $type"
    }
}
'All six opening runes use the late turn-start hook'

$thief=$ext.GetType('MedievalHextech.Characters.Thief.Silver.MhtPhantomThief',$true)
$thief.GetMethod('RegisterField',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@())
$field=$thief.GetField('Free',[Reflection.BindingFlags]'NonPublic,Static').GetValue($null)
foreach($patch in 'CostPatch','SpendPatch'){
$m=$thief.GetNestedType($patch,'NonPublic').GetMethod('Postfix',[Reflection.BindingFlags]'NonPublic,Static')
foreach($free in $false,$true){
$field.Set($stone,$free)
$v=[object[]]@($stone,4)
$m.Invoke($null,$v)
if($v[1] -ne $(if($free){0}else{4})){throw 'cost mismatch'}
}
}
'Phantom Thief checks pass'


$copy=New-BlankModel $stoneType
$other=New-BlankModel $stoneType
$field.Clone($stone,$copy)
if(!$field.Get($copy) -or $field.Get($other)){throw 'Copy or same-name isolation failed'}
$props=[Activator]::CreateInstance($field.GetType().GetMethod('Export').GetParameters()[1].ParameterType)
$field.Export($stone,$props)
$field.Import($other,$props)
if(!$field.Get($other)){throw 'save/restore failed'}
'Clone, same-name isolation and save field round trip passed'
$stoneGuard=$rune.GetNestedType('DeserializationGuard','NonPublic')
$flags=[Reflection.BindingFlags]'NonPublic,Static'
$prefix=$stoneGuard.GetMethod('Prefix',$flags)
$final=$stoneGuard.GetMethod('Finalizer',$flags)
$save=[Activator]::CreateInstance($prefix.GetParameters()[0].ParameterType)
$save.CurrentUpgradeLevel=4
$ctx=[object[]]@($save,0)
$prefix.Invoke($null,$ctx)
$model.GetField('<IsMutable>k__BackingField','NonPublic,Instance').SetValue($copy,$true)
$limit=$rune.GetNestedType('MaxUpgradeLevelPatch','NonPublic').GetMethod('Postfix',$flags)
$v=[object[]]@($copy,1)
$limit.Invoke($null,$v)
if($v[1] -lt 4){throw 'load cap'}
$final.Invoke($null,@($ctx[1]))
$v[1]=1
$limit.Invoke($null,$v)
if($v[1] -ne 1){throw 'guard leaked'}
'Load guard reset passed'
# Simulate the game's SpendEnergy(0) capture on a free X-cost card.
$instanceFlags=[Reflection.BindingFlags]'NonPublic,Public,Instance'
$staticFlags=[Reflection.BindingFlags]'NonPublic,Static'
$combatType=$game.GetType('MegaCrit.Sts2.Core.Entities.Players.PlayerCombatState',$true)
$combat=New-BlankModel $combatType
$combatType.GetField('_energy',$instanceFlags).SetValue($combat,5)
$playerType.GetField('<PlayerCombatState>k__BackingField',$instanceFlags).SetValue($player,$combat)
$costField=$card.GetField('_energyCost',$instanceFlags)
$cost=[Activator]::CreateInstance($costField.FieldType,[object[]]@($stone,0,$true))
$costField.SetValue($stone,$cost)
$capture=$thief.GetNestedType('CaptureFreeXPatch','NonPublic')
foreach($free in $false,$true){
    $field.Set($stone,$free)
    $argsX=[object[]]@($stone,0,$null)
    $capture.GetMethod('Prefix',$staticFlags).Invoke($null,$argsX)
    $cost.CapturedXValue=0
    $capture.GetMethod('Postfix',$staticFlags).Invoke($null,@($stone,$argsX[2]))
    if($cost.CapturedXValue -ne $(if($free){5}else{0}) -or $combat.Energy -ne 5){throw 'free X capture mismatch'}
}
'Free X, normal X isolation and energy checks passed'
$rng=$ext.GetType('MedievalHextech.Runes.MhtRng',$true).GetMethod('FallbackIndex',$staticFlags)
$rolls=foreach($i in 0..15){$rng.Invoke($null,[object[]]@(17,'seed',1,4,[string[]]@("test","$i")))}
if(($rolls | Sort-Object -Unique).Count -lt 2 -or ($rolls | Where-Object {$_ -lt 0 -or $_ -ge 17})){throw 'RNG fallback'}
"Stable fallback $rolls"
$baseRune=$ext.GetType('MedievalHextech.Runes.MhtRuneBase',$true)
$all=@($ext.GetTypes()|Where-Object {!$_.IsAbstract -and $_.IsSubclassOf($baseRune)})
"Rune count $($all.Count)"
# Every card-granting upgrade must show the exact card in the selection footer.
foreach($type in $all | Where-Object { $_.Name -like 'MhtUpgrade*' }){
    $target=(New-BlankModel $type).SelectionFooterCardType
    if($type.Name -in 'MhtUpgradeLuteNote','MhtUpgradeRandom'){
        if($target){throw "Unexpected pickup card for $type"}
    } elseif(!$target -or !$target.IsSubclassOf($card)){
        throw "Missing pickup card for $type"
    }
}
$patches=@($ext.GetTypes()|Where-Object {$_.CustomAttributes.AttributeType.Name -contains 'HarmonyPatch'})
"Patch classes $($patches.Count)"
foreach($lang in 'eng','zhs'){
$loc=Get-Content "MedievalHextech/MedievalHextech/localization/$lang/relics.json" -Raw | ConvertFrom-Json -AsHashtable
foreach($type in $all){
$key='MEDIEVALHEXTECH-'+($type.Name -creplace '([a-z0-9])([A-Z])','$1_$2').ToUpperInvariant()
foreach($suffix in 'title','description'){if(!$loc["$key.$suffix"]){throw "Missing $lang $key.$suffix"}}
}
}
$issues=@()
foreach($type in $patches){
foreach($attr in $type.GetCustomAttributes($false) | Where-Object {$_.GetType().Name -eq 'HarmonyPatch'}){
$info=$attr.info
$method=$info.methodName
if($info.methodType -eq 'Getter'){$method="get_$method"}
$methods=@($info.declaringType.GetMethods('Instance,NonPublic,Public,Static')|Where-Object Name -eq $method)
if(!$methods.Count){$issues+="$type missing $method"; continue}
foreach($hook in $type.GetMethods('Static,Public,NonPublic')|Where-Object { $_.CustomAttributes.AttributeType.Name -match 'HarmonyPrefix|HarmonyPostfix|HarmonyFinalizer'}){
foreach($arg in $hook.GetParameters()){
if($arg.Name -like '__*'){continue}
if(!($methods|Where-Object {$_.GetParameters().Name -contains $arg.Name})){$issues+="$type $method cannot bind $($arg.Name)"}
}
}
}
}
"Patch target check $version issues $($issues.Count)"
$issues

if($issues.Count){throw 'Patch targets invalid'}
} finally {
    Pop-Location
}
