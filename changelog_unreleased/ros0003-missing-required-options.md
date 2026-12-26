### Fixed

- Fix analyzer ROS0003 to report every enabled analyzer whose required option is not set
  - Previously, some analyzers were not reported when more required options were missing at once.
  - RCS0020, RCS0021, RCS0058, RCS0059, RCS0060, RCS0061, RCS1260 and RCS1264 were never reported.
