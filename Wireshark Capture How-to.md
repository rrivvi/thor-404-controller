**Note:** This how-to covers only Linux. I had to recall these steps after having forgotten how, so I hope this is useful for anybody else trying to look into this keyboard.

Before all this, make sure you have the correct software (this tutorial covers Wireshark + VirtualBox), and that you're in the correct user groups so as to avoid problems with permissions. You should add yourself to these user groups if you haven't already: `vboxusers`, `usbmon`, `wireshark`

Additionally, make sure you have a USB filter set up in your VM's settings, so that the keyboard is passed through (Be aware that you won't be able to use the keyboard on your host machine when your VM is using it):

<img width="1101" height="664" alt="image" src="https://github.com/user-attachments/assets/fe393905-132a-4418-a71e-3be9f570e563" />

---

From what I know, we are interested in the fragment data (bytes 64-127): the whole packet's Length should be 128, URB_CONTROL out, they should have Setup Data with Request Type 0x21.

Here's a quick setup overview:

1) To expose usb traffic to wireshark, run `sudo modprobe usbmon`

2) Open wireshark, and choose the usbmon corresponding to the bus on which your keyboard is on

<img width="796" height="323" alt="image" src="https://github.com/user-attachments/assets/fe39ebc4-cd80-4d9f-adfd-1b29fa36bf4e" />

3) Filter I use to only show Host-to-Device packets: `usb.bmRequestType == 0x21`.

4) You'll likely also use `usb.device_address` (and `usb.bus_id` if you chose usbmon0) in order to further filter these (use `lsusb` to see which bus and address).

Here's what an example capture will look like:

<img width="1213" height="893" alt="image" src="https://github.com/user-attachments/assets/e1d9de8b-9caf-4b48-bbbe-c8c5dfa1f623" />
