# EJ2 Document editor Services

The service is public: the advisor's browser calls it from cgp-platform. It only exposes what
the front uses, and keeps no file and fetches no URL: the remote images of an HTML input get a
placeholder instead of being downloaded. Do not add an endpoint that reads or writes a file, or
downloads a URL given by the caller.

## Available Web API services
* Import
* LoadString
* SystemClipboard
* RestrictEditing

## Import
Converts an uploaded Word document (.dotx, .docx, .docm, .dot, .doc), rich text (.rtf) or text
(.txt) document into SFDT, the format the document editor opens. Up to 30 MB.

## LoadString
Converts an HTML string into SFDT. The front uses it for the table previews of the template
variables.

## SystemClipboard
Pastes the system clipboard data (HTML, RTF or text), keeping its formatting.

## RestrictEditing
Computes the hash of a restrict editing password, used by the editor on protected content.
