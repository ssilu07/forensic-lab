# Google Play Store Automation Guide

This project (`com.royals.forensiclab`) is configured with:
1. **GitHub Actions CI/CD** (`.github/workflows/playstore-deploy.yml`) — automatically builds a signed `.aab` and uploads it to Google Play Console.
2. **Local Build Script** (`scripts/build-aab.ps1`) — builds a signed `.aab` locally from PowerShell in one command.

---

## Option 1: GitHub Actions Auto-Deploy (Recommended)

### Step 1: Add GitHub Repository Secrets
Go to your GitHub repo **Settings → Secrets and variables → Actions → New repository secret** and add:

| Secret Name | Value / How to Get It |
|---|---|
| `UNITY_LICENSE` | Contents of your Unity `.ulf` license file (see [GameCI Activation](https://game.ci/docs/github/activation)) |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |
| `ANDROID_KEYSTORE_BASE64` | Base64 string of `forensiclab-release.jks` (run PowerShell command below) |
| `ANDROID_KEYSTORE_PASS` | Your keystore password |
| `ANDROID_KEYALIAS_NAME` | Your key alias (e.g. `key0`) |
| `ANDROID_KEYALIAS_PASS` | Your key alias password |
| `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` | Full JSON contents of your Google Play Service Account key |

#### Encode `forensiclab-release.jks` to Base64 (PowerShell):
```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("forensiclab-release.jks")) | Set-Clipboard
```
This copies the Base64 string directly to your clipboard—paste it into `ANDROID_KEYSTORE_BASE64`.

#### Create `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON`:
1. Open **Google Play Console → Setup → API access** (or Google Cloud Console → IAM & Admin → Service Accounts).
2. Create a Service Account, generate a **JSON key**, and download it.
3. In **Google Play Console → Users and permissions**, invite that service account email and grant **Release to testing tracks / Release apps to production** permissions for `ForensicLab`.
4. Paste the entire `.json` file contents into the `GOOGLE_PLAY_SERVICE_ACCOUNT_JSON` secret.

> **Important (First-Time App):** Google Play API requires your **very first `.aab`** to be uploaded manually once in Play Console (to register the package `com.royals.forensiclab`). After that, every future release is 100% automated. If your app is still in draft state, choose `status: draft` in the workflow dispatch.

### Step 2: Trigger Deployment
- **Automatic:** Push a version tag:
  ```powershell
  git tag v0.1.0
  git push origin v0.1.0
  ```
- **Manual:** Go to GitHub **Actions → Build & Deploy to Google Play Store → Run workflow**, pick `track` (`internal`, `alpha`, `beta`, `production`), and click **Run workflow**.

---

## Option 2: Local One-Command Signed `.aab` Build
Signing passwords are read from `keystore.properties` in the project root (gitignored, never commit it):
```
storePassword=...
keyPassword=...
```
or from the `FORENSICLAB_KEYSTORE_PASS` and `FORENSICLAB_KEY_PASS` environment variables.

Run this in PowerShell from the project root:
```powershell
.\scripts\build-aab.ps1 -BumpVersion
```
This increments `AndroidBundleVersionCode` and outputs the signed bundle at `Builds\Android\ForensicLab_Release.aab`.
