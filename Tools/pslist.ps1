Get-Process | Where-Object { $_.Name -like 'KenshiLike*' } | ForEach-Object {
  "{0}  {1}  {2}" -f $_.Id, $_.Name, $_.Path
}
