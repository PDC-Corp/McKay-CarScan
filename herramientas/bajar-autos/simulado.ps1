# Servidor de mentira para probar el bajador sin clave ni internet.
$h = New-Object Net.HttpListener; $h.Prefixes.Add('http://127.0.0.1:8099/'); $h.Start(); $v = @{}
while ($true) {
    $c = $h.GetContext(); $p = $c.Request.Url.AbsolutePath; $m = $c.Request.QueryString['model']
    if ($p -like '*.png') { $b = [byte[]](137,80,78,71) + (New-Object byte[] 500) }
    elseif ($p -eq '/v1/usage') { $b = [Text.Encoding]::UTF8.GetBytes('{"success":true,"plan":"payg","month":"' + $(if ($c.Request.Headers['Authorization'] -like '*enero*') { '2027-01' } elseif ($c.Request.Headers['Authorization'] -like '*febrero*') { '2027-02' } elseif ($c.Request.Headers['Authorization'] -like '*marzo*') { '2027-03' } elseif ($c.Request.Headers['Authorization'] -like '*abril*') { '2027-04' } else { '2026-12' }) + '","images_delivered":' + $(if ($c.Request.Headers['Authorization'] -like '*otra*') { 0 } else { 100 }) + ',"images_included":100}') }
    else {
        $v[$m] = 1 + $v[$m]
        $poco = $c.Request.Headers['Authorization'] -like '*poco*'; if ($poco) { $dados++ }
        if ($poco -and $dados -gt 60) { $c.Response.StatusCode = 402; $t = '{"success":false,"error":{"code":"insufficient_balance"}}' }
        elseif ($m -in 'Virtus', 'Sentra', 'Idea' -and $v[$m] -lt 3) { $c.Response.StatusCode = 202; $t = '{"success":true,"status":"pending","retry_after":1}' }
        elseif ($m -in 'Celta', 'Tiida', 'Partner Origin', 'Berlingo First') { $c.Response.StatusCode = 422; $t = '{"success":false,"error":{"code":"render_failed"}}' }
        else { $t = '{"success":true,"status":"ready","image":{"url":"http://127.0.0.1:8099/img/a.webp"}}' }
        $b = [Text.Encoding]::UTF8.GetBytes($t)
    }
    $c.Response.OutputStream.Write($b, 0, $b.Length); $c.Response.Close()
}
