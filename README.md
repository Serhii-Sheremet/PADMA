# PADMA (Personal Astrological Diary mobile application)

PADMA is a personal astrological diary designed for practitioners of Jyotish (Vedic astrology).

It provides detailed analysis of planetary transits, nakshatras, yogas, and other traditional calculations, helping users evaluate time periods for their own astrological interpretation and practice.

## ✨ Features

**Calendar & day analysis**
- Monthly calendar with color-coded Panchanga segments for every day
- Planet markers on the calendar: sign changes (including Rahu/Ketu), retrograde motion, exaltation/debilitation, eclipses
- Day overview with swipe navigation between days
- Detailed day timeline: Panchanga, 30 Muhurtas, special Yogas, eclipses and planetary positions with time-exact segments
- Lagna and Moon-based analysis relative to the natal chart

**Transits**
- Monthly planet transits overview
- Yearly planet transits overview with drill-down to month and day
- Natal and transit charts (North Indian style), current or relative to the natal chart
- Birth time rectification preview

**Personal diary**
- Profiles with birth and living locations and automatic time zone detection
- Personal notes and events on the day timeline, with optional reminders
- Retention policy to automatically clean up old completed events

**Customization**
- Calculation settings: mean/true nodes, Hora and Muhurta/Ghati schemes, Mrityu Bhaga methods, sunrise definition, first day of the week
- Customizable colors
- Languages: English, Ukrainian, Polish, Russian

**Privacy**
- All calculations and personal data stay on the device: no account, no cloud sync, no ads or analytics
- In-app feedback form

## 📱 Platforms

| Platform | Status |
|---|---|
| Android 7.0+ | ✅ Released — [Google Play](https://play.google.com/store/apps/details?id=com.ssheremet.padma) |
| iOS | ✅ Works — not yet published on the App Store |
| Windows | ✅ Works — mobile-oriented UI |
| macOS (Mac Catalyst) | ✅ Works — mobile-oriented UI |

A separate desktop application for Windows and macOS, with a native desktop UI built on the same calculation engine, is being developed in parallel. For more details, please contact the [author](https://github.com/Serhii-Sheremet).

## ⚙️ Technology

- .NET 10 / .NET MAUI
- Swiss Ephemeris
- Syncfusion UI components

## 🔑 Build Secrets

License keys and service IDs are not stored in the repository.
Before building, copy `PADMA/secrets.props.example` to `PADMA/secrets.props` and fill in your own values
(or set the environment variables `SYNCFUSION_LICENSE_KEY`, `EMAILJS_SERVICE_ID`, `EMAILJS_TEMPLATE_ID`).

- Release builds fail if any of these values is missing.
- Debug builds work without them, but Syncfusion controls show a license warning and the in-app feedback form cannot send messages.

`secrets.props` is ignored by git and must never be committed.

## ⚠️ Disclaimer

This application is intended for informational and personal use only.  
It does not provide professional, medical, financial, or legal advice.

## 📄 License

This project is licensed under the MIT License.

## 🔗 Third-Party Libraries

This project uses **Swiss Ephemeris**, which is licensed under the AGPL.

This means that the application is distributed in compliance with the AGPL license requirements.

See: https://www.astro.com/swisseph/

## ❤️ Support

If you find this project useful and would like to support its development, you can do so here:

👉 PayPal:  **https://paypal.me/ssheremet71**

👉 Ko-Fi:   **https://ko-fi.com/ssheremet**

Your support is completely voluntary and greatly appreciated.

---

© 2017–2026 Serhii Sheremet
