# PADMA (Personal Astrological Diary mobile application)

PADMA is a personal astrological diary designed for practitioners of Jyotish (Vedic astrology).

It provides detailed analysis of planetary transits, nakshatras, yogas, and other traditional calculations, helping users evaluate time periods for their own astrological interpretation and practice.

## ✨ Features

- Daily and Monthly transits overview
- Detailed time segments
- Lagna and Moon-based analysis
- Natal and Transit Charts
- Visual calendar with color-coded segments
- User events and reminders
- Customizable calculation settings
- Customizable color settings
- Profiles system
- Multi-language support

## 📱 Platforms

- Android (primary)
- Windows (for development and testing)
- iOS (in progress)
- MacOS (coming soon)

## ⚙️ Technology

- .NET MAUI
- Swiss Ephemeris
- Syncfusion UI components

## 🔑 Build Secrets

License keys and service IDs are not stored in the repository.
Before building, copy `PADMA/secrets.props.example` to `PADMA/secrets.props` and fill in your own values
(or set the environment variables `SYNCFUSION_LICENSE_KEY`, `EMAILJS_SERVICE_ID`, `EMAILJS_TEMPLATE_ID`).

- Without a Syncfusion key the app still builds, but Syncfusion controls show a trial-license banner.
- Without EmailJS values the in-app feedback form cannot send messages.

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
