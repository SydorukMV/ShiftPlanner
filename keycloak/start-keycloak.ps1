$root = Split-Path -Parent $PSScriptRoot
$env:JAVA_HOME = Join-Path $root "tools\jdk-21.0.13.1+2"
$env:KC_BOOTSTRAP_ADMIN_USERNAME = "admin"
$env:KC_BOOTSTRAP_ADMIN_PASSWORD = "admin"
$keycloak = Join-Path $root "tools\keycloak-26.8.2"
New-Item -ItemType Directory -Force (Join-Path $keycloak "data\import") | Out-Null
Copy-Item (Join-Path $PSScriptRoot "shift-planner-realm.json") (Join-Path $keycloak "data\import") -Force
& (Join-Path $keycloak "bin\kc.bat") start-dev --http-port 8080 --import-realm
