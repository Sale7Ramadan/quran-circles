# Render a reviewable route index from a trusted, locally generated OpenAPI document.
param([Parameter(Mandatory)][System.Collections.IDictionary]$Document)
$ErrorActionPreference = 'Stop'

function Get-PayloadName($content) {
    if (!$content) { return '—' }
    $json = $content['application/json']
    if (!$json) { return ($content.Keys | Sort-Object) -join ', ' }
    $schema = $json.schema
    if ($schema.oneOf) { $schema = $schema.oneOf | Where-Object { $_.'$ref' } | Select-Object -First 1 }
    if ($schema.items) { return ($schema.items.'$ref' -split '/')[-1] + '[]' }
    if (!$schema.'$ref') { throw 'Unknown JSON shape' }
    return ($schema.'$ref' -split '/')[-1]
}

'# API v1'
''
'المسارات نسبية إلى `/api/v1`. الرمز `—` يعني غياب الجسم. تعرض الأعمدة أنواع البيانات وحالات النجاح. راجع OpenAPI للترويسات والمعاملات والحقول والصلاحيات، و[دليل الربط](../../M10_REVIEW.md) لمسارات الهاتف.'
''
'| Method | Path | Operation | Body | Success |'
'|---|---|---|---|---|'
foreach ($route in ($Document.paths.Keys | Sort-Object -Culture en-US)) {
    foreach ($method in ($Document.paths[$route].Keys | Sort-Object -Culture en-US)) {
        $op = $Document.paths[$route][$method]
        $body = Get-PayloadName $op.requestBody.content
        if ($op.requestBody -and !$op.requestBody.required) { $body += '?' }
        $success = foreach ($status in ($op.responses.Keys -like '2*' | Sort-Object)) {
            "$status $(Get-PayloadName $op.responses[$status].content)"
        }
        '| {0} | `{1}` | `{2}` | {3} | {4} |' -f $method.ToUpperInvariant(),$route.Substring(7),$op.operationId,$body,($success -join ' / ')
    }
}
