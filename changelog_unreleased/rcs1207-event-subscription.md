### Fixed

- Fix analyzer RCS1207 to not suggest converting method group to anonymous function when subscribing to or unsubscribing from an event
  - An event handler converted to an anonymous function could not be unsubscribed.
