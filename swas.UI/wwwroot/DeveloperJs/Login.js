$(function () {
    "use strict";

    const form = document.getElementById("account");

    const usernameInput = form
        ? form.querySelector("#Input_UserName")
        : null;

    const passwordInput = form
        ? form.querySelector('input[name="Input.Password"]')
        : null;

    const cryptoKeyInput = document.getElementById("spnhdns");

    const usernamePattern = /^[A-Za-z0-9 @.,():\/&_-]+$/;

    let isSubmitting = false;

    // Display messages
    function showMessage(icon, title, message) {

        if (window.Swal && typeof window.Swal.fire === "function") {

            window.Swal.fire({
                icon: icon,
                title: title,
                text: message
            });

        } else {

            window.alert(title + ": " + message);
        }
    }

    // Encrypt data using CryptoJS
    function encryptData(text, cryptoKey) {

        if (!window.CryptoJS ||
            !window.CryptoJS.AES ||
            typeof window.CryptoJS.AES.encrypt !== "function") {

            throw new Error("Encryption library is unavailable.");
        }

        return window.CryptoJS.AES.encrypt(text, cryptoKey).toString();
    }

    // Prevent copy, paste and cut
    [usernameInput, passwordInput].forEach(function (input) {

        if (!input) {
            return;
        }

        ["paste", "copy", "cut"].forEach(function (eventName) {

            input.addEventListener(eventName, function (event) {
                event.preventDefault();
            });

        });
    });

    // Show or hide password
    const container = document.getElementById("show_hide_password");

    if (container && passwordInput) {

        const checkbox = container.querySelector(
            'input[type="checkbox"]'
        );

        if (checkbox) {

            checkbox.addEventListener("change", function () {

                passwordInput.type = checkbox.checked
                    ? "text"
                    : "password";
            });
        }
    }

    // Username character validation
    if (usernameInput) {

        usernameInput.addEventListener("keydown", function (event) {

            // Allow shortcut and navigation keys
            if (event.ctrlKey ||
                event.altKey ||
                event.metaKey ||
                event.isComposing ||
                event.key.length !== 1) {

                return;
            }

            if (!usernamePattern.test(event.key)) {
                event.preventDefault();
            }

        });
    }

    // Login form submission
    if (form) {

        $(form).on("submit", function (event) {

            event.preventDefault();

            // Prevent duplicate submissions
            if (isSubmitting) {
                return;
            }

            // Check required HTML elements
            if (!usernameInput || !passwordInput) {

                showMessage(
                    "error",
                    "Login Failed",
                    "Unable to load the login fields. Please refresh the page."
                );

                return;
            }

            const cryptoKey = cryptoKeyInput
                ? cryptoKeyInput.innerHTML
                : "";

            const originalUsername = usernameInput.value;
            const username = originalUsername.trim();

            // Do not trim the password
            const password = passwordInput.value;

            // Validate encryption key
            if (!cryptoKey || !cryptoKey.trim()) {

                showMessage(
                    "error",
                    "Session Expired",
                    "Login security key missing. Please refresh the page."
                );

                return;
            }

            // Mandatory field validation
            if (!username || !password) {

                showMessage(
                    "warning",
                    "Missing Fields",
                    "Username and Password are required!"
                );

                return;
            }

            // Validate complete username
            if (!usernamePattern.test(username)) {

                showMessage(
                    "warning",
                    "Invalid Username",
                    "Use only letters, numbers, spaces and these symbols: @ . , ( ) - : / & _"
                );

                return;
            }

            // HTML form validation
            if (!form.reportValidity()) {
                return;
            }

            // jQuery validation, if available
            if (typeof $.fn.valid === "function" &&
                !$(form).valid()) {

                return;
            }

            isSubmitting = true;

            try {

                // Encrypt username and password
                const encUser = encryptData(username, cryptoKey);
                const encPass = encryptData(password, cryptoKey);

                if (!encUser || !encPass) {
                    throw new Error("Encryption returned an empty value.");
                }

                // Set encrypted values
                usernameInput.value = encUser;
                passwordInput.value = encPass;

                // Native submit avoids recursive submit events
                HTMLFormElement.prototype.submit.call(form);

            } catch {

                // Restore original values if encryption fails
                usernameInput.value = originalUsername;
                passwordInput.value = password;

                isSubmitting = false;

                showMessage(
                    "error",
                    "Login Failed",
                    "Unable to process login. Please try again."
                );
            }
        });

        // Handle browser back navigation
        window.addEventListener("pageshow", function (event) {

            if (event.persisted && isSubmitting) {

                isSubmitting = false;

                if (usernameInput) {
                    usernameInput.value = "";
                }

                if (passwordInput) {
                    passwordInput.value = "";
                }
            }
        });
    }

    // Maximum character length validation
    $(".char-limit").each(function () {

        const inputField = $(this);

        const maxLength = Number(inputField.attr("maxlength"));

        if (!Number.isInteger(maxLength) || maxLength <= 0) {
            return;
        }

        const errorMsg = inputField
            .closest(".col-12")
            .find(".charErrorMsg");

        inputField.on("input", function () {

            const value = inputField.val();

            const reachedLimit =
                typeof value === "string" &&
                value.length >= maxLength;

            errorMsg.toggleClass("d-none", !reachedLimit);
        });
    });
});
