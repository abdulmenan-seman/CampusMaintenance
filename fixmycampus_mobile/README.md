# CampusFix Mobile

Flutter client for the existing CampusFix API. It supports Reporter and
Technician accounts and does not change the .NET backend or Angular client.

## Run locally

```powershell
flutter pub get
flutter run
```

The Android emulator uses `http://10.0.2.2:5117/api` by default; Flutter web
uses `http://localhost:5117/api`. For a physical device or a deployed API,
provide its reachable base URL:

```powershell
flutter run --dart-define=API_BASE_URL=https://your-api-host/api
```

Release builds require an HTTPS URL. Local HTTP is enabled only in the Android
debug manifest. Flutter web also requires the API operator to allow the web
development origin through backend CORS configuration.

## Validate

```powershell
flutter analyze
flutter test
flutter build apk --release --dart-define=API_BASE_URL=https://your-api-host/api
```

## API limitations

The app implements the endpoints currently exposed by the backend, including
in-app notifications. The backend does not currently expose mobile device
registration or push delivery, a technician-history endpoint, or floor and
reporter-contact fields in assignment summaries. Those Phase 8 items require
backend support and are intentionally not simulated by the client.
