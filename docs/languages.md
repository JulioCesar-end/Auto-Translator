# Supported languages

## Translation

Both selectors list one entry per base language. Brazilian and European Portuguese and simplified and traditional Chinese have separate entries. You can also type regional tags such as `fr-CA` or `en-GB`. **Detectar idioma** is available for the source only.

The selectors use Brazilian Portuguese names from [Unicode CLDR](https://github.com/unicode-org/cldr-json/tree/49.0.0), independently of the Windows display language.

Translation coverage depends on the configured provider and installed models. LibreTranslate receives separate codes for Brazilian Portuguese and traditional Chinese, and uses the base language for most other regional tags. Gemini receives the selected language tags. [LibreTranslate supported languages](https://docs.libretranslate.com/guides/supported_languages/)

## Image OCR

The Windows app includes English and Portuguese Tesseract models. For other languages, download the corresponding `.traineddata` from [Tesseract's model repository](https://github.com/tesseract-ocr/tessdata_fast/tree/4.1.0), put it in `%APPDATA%\AutoTranslator\tessdata` and select the source language. For example, French uses `fra.traineddata` and Japanese uses `jpn.traineddata`.

With **Detectar idioma** selected, OCR uses the Windows display language model when installed and falls back to English. To recognize an image written in a different language, select that language explicitly. The model used to read the image is independent of the target language.

The bundled Portuguese model comes from [tessdata_fast 4.1.0](https://github.com/tesseract-ocr/tessdata_fast/tree/4.1.0) under the [Apache 2.0 license](../src/AutoTranslator.Gui/tessdata/LICENSE-tessdata-fast.txt).
