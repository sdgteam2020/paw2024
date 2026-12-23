$(document).ready(function () {

    const $form = $("#registerForm");

    const $password = $form.find(
        'input[name="Input.Password"]'
    );

    const $confirmPassword = $form.find(
        'input[name="Input.ConfirmPassword"]'
    );


    // ==================================================
    // 1. Registration Password Validation
    // ==================================================

    if ($form.length) {

        if ($password.length !== 1 ||
            $confirmPassword.length !== 1) {

            console.error(
                "Registration password fields could not be located."
            );
        }

        let submitted = false;

        // Create validation message element if missing
        function getErrorElement(id, $field) {

            let $error = $form.find("#" + id);

            if (!$error.length && $field.length) {

                $error = $("<span>", {
                    id: id,
                    class: "text-danger d-block",
                    "aria-live": "polite"
                });

                const $inputGroup = $field.closest(".input-group");

                if ($inputGroup.length) {

                    $inputGroup.after($error);

                } else {

                    $field.after($error);
                }
            }

            return $error;
        }


        const $passwordError = getErrorElement(
            "passwordClientError",
            $password
        );

        const $confirmPasswordError = getErrorElement(
            "confirmPasswordClientError",
            $confirmPassword
        );


        // ==============================================
        // Validate Password and Confirm Password
        // ==============================================

        function validatePasswords(showRequired = false) {

            if ($password.length !== 1 ||
                $confirmPassword.length !== 1) {

                return false;
            }

            const password = $password.val() || "";

            const confirmPassword =
                $confirmPassword.val() || "";


            // Read ASP.NET Core Identity password policy

            const minLength = Math.max(

                Number(
                    $password.attr("data-minlength") || 0
                ),

                Number(
                    $password.attr("data-val-length-min") || 0
                )
            );

            const maxLength = 15;

            const requireUppercase =
                $password.attr("data-require-uppercase") === "true";

            const requireLowercase =
                $password.attr("data-require-lowercase") === "true";

            const requireDigit =
                $password.attr("data-require-digit") === "true";

            const requireSpecial =
                $password.attr("data-require-special") === "true";

            const requiredUniqueChars = Number(
                $password.attr("data-unique-chars") || 0
            );

            const allowedCharacters = /^[A-Za-z0-9_@]+$/;

            let passwordError = "";

            let confirmPasswordError = "";


            // ==========================================
            // Password Validation
            // ==========================================

            if (password.length === 0) {

                if (showRequired) {

                    passwordError = "Password is required.";
                }

            } else if (!allowedCharacters.test(password)) {

                passwordError =
                    "Only alphabets, numbers, _ and @ are allowed.";

            } else if (password.length < minLength) {

                passwordError =
                    "Password must contain at least "
                    + minLength + " characters.";

            } else if (password.length > maxLength) {

                passwordError =
                    "Password cannot exceed "
                    + maxLength + " characters.";

            } else if (
                requireUppercase && !/[A-Z]/.test(password)
            ) {

                passwordError =
                    "Password must contain at least one uppercase letter.";

            } else if (
                requireLowercase && !/[a-z]/.test(password)
            ) {

                passwordError =
                    "Password must contain at least one lowercase letter.";

            } else if (
                requireDigit && !/[0-9]/.test(password)
            ) {

                passwordError =
                    "Password must contain at least one number.";

            } else if (
                requireSpecial && !/[_@]/.test(password)
            ) {

                passwordError =
                    "Password must contain at least one _ or @.";

            } else if (
                new Set(password).size < requiredUniqueChars
            ) {

                passwordError =
                    "Password must contain at least "
                    + requiredUniqueChars + " unique characters.";
            }


            // ==========================================
            // Confirm Password Validation
            // ==========================================

            if (confirmPassword.length === 0) {

                if (showRequired) {

                    confirmPasswordError =
                        "Confirm Password is required.";
                }

            } else if (password !== confirmPassword) {

                confirmPasswordError =
                    "Password and Confirm Password do not match.";

            } else if (
                !allowedCharacters.test(confirmPassword)
            ) {

                confirmPasswordError =
                    "Only alphabets, numbers, _ and @ are allowed.";

            } else if (
                confirmPassword.length > maxLength
            ) {

                confirmPasswordError =
                    "Confirm Password cannot exceed 15 characters.";
            }


            // ==========================================
            // Display Validation Messages
            // ==========================================

            $passwordError
                .removeClass("d-none")
                .text(passwordError);

            $confirmPasswordError
                .removeClass("d-none")
                .text(confirmPasswordError);


            $password.toggleClass(
                "is-invalid",
                passwordError !== ""
            );

            $confirmPassword.toggleClass(
                "is-invalid",
                confirmPasswordError !== ""
            );


            $password.attr(
                "aria-invalid",
                passwordError !== "" ? "true" : "false"
            );

            $confirmPassword.attr(
                "aria-invalid",
                confirmPasswordError !== "" ? "true" : "false"
            );


            return passwordError === "" &&
                confirmPasswordError === "" &&
                password.length > 0 &&
                confirmPassword.length > 0 &&
                password === confirmPassword;
        }


        // ==============================================
        // Real-Time Password Validation
        // ==============================================

        $form.on(

            "input change keyup focusout",

            'input[name="Input.Password"], ' +
            'input[name="Input.ConfirmPassword"]',

            function () {

                validatePasswords(submitted);
            }
        );


        // ==============================================
        // Prevent Registration If Validation Fails
        // ==============================================

        function checkRegistration(event) {

            submitted = true;

            if ($password.length !== 1 ||
                $confirmPassword.length !== 1) {

                event.preventDefault();
                event.stopImmediatePropagation();

                alert("Registration password fields are missing.");

                return false;
            }

            if (!validatePasswords(true)) {

                event.preventDefault();
                event.stopImmediatePropagation();

                if ($password.hasClass("is-invalid")) {

                    $password.trigger("focus");

                } else {

                    $confirmPassword.trigger("focus");
                }

                return false;
            }

            return true;
        }


        // ==============================================
        // Validate When Register Button Is Clicked
        // ==============================================

        $form[0].addEventListener("click", function (event) {

            const registerButton =
                event.target.closest("#btnsearch");

            if (registerButton) {

                checkRegistration(event);
            }

        }, true);


        // ==============================================
        // Validate Form Submission Including Enter Key
        // ==============================================

        $form[0].addEventListener("submit", function (event) {

            checkRegistration(event);

        }, true);
    }


    // ==================================================
    // 2. Populate Unit Dropdown
    // ==================================================

    if (typeof populateddlUnit === "function") {

        try {

            populateddlUnit();

        } catch (error) {

            console.error("Unit dropdown loading failed:", error);
        }
    }


    // ==================================================
    // 3. Initialize Select2 Dropdowns
    // ==================================================

    if (typeof $.fn.select2 === "function") {

        const $susNo = $("#UnitSusNo");

        if ($susNo.length &&
            !$susNo.hasClass("select2-hidden-accessible")) {

            $susNo.select2({

                placeholder: "-- Select Sus No --",

                allowClear: true,

                minimumResultsForSearch: 0,

                width: "100%",

                dropdownParent: $susNo.closest(".modal").length
                    ? $susNo.closest(".modal")
                    : $(document.body)

            });
        }


        $(".dropdownsearch").each(function () {

            const $dropdown = $(this);

            if (!$dropdown.hasClass("select2-hidden-accessible")) {

                $dropdown.select2({
                    width: "100%"
                });
            }

        });


        const $appointment = $("#Input_appointment");

        if ($appointment.length &&
            !$appointment.hasClass("select2-hidden-accessible")) {

            $appointment.select2({
                width: "100%"
            });
        }
    }


    // ==================================================
    // 4. Redirect to Login Page
    // ==================================================

    $("#btn-close").on("click", function () {

        window.location.href = "/Identity/Account/Login";

    });


    // ==================================================
    // 5. Open Unit Registration Modal
    // ==================================================

    $(document).on(
        "click",
        ".plus, .pluscircle",
        function (e) {

            e.preventDefault();

            $("#UnitAdd").modal("show");

        }
    );


    // ==================================================
    // 6. Maximum Character Limit Validation
    // ==================================================

    $(".char-limit").each(function () {

        const $input = $(this);

        const maxLength = Number(
            $input.data("maxlength")
        );

        const $errorMsg = $input.siblings(
            ".charErrorMsg"
        );

        if (!Number.isFinite(maxLength) || maxLength <= 0) {

            return;
        }

        $input.on("input", function () {

            const value = String($input.val() || "");

            if (value.length > maxLength) {

                $input.val(
                    value.substring(0, maxLength)
                );

                $errorMsg.removeClass("d-none");

            } else {

                $errorMsg.addClass("d-none");
            }

        });

    });


    // ==================================================
    // 7. General Input Character Validation
    // ==================================================

    $form.on("keypress", ".form-control", function (e) {

        const keyCode = e.which || e.keyCode;

        const isPasswordField =
            this.name === "Input.Password" ||
            this.name === "Input.ConfirmPassword";


        // Password validation is handled separately

        if (isPasswordField) {

            return true;
        }


        // Allow keyboard shortcuts and control keys

        if (e.ctrlKey ||
            e.metaKey ||
            e.altKey ||
            keyCode < 32) {

            return true;
        }


        const isAlphaNumeric =
            (keyCode >= 65 && keyCode <= 90) ||
            (keyCode >= 97 && keyCode <= 122) ||
            (keyCode >= 48 && keyCode <= 57);


        const isAllowedSpecialCharacter =
            keyCode === 32 ||  // Space
            keyCode === 95 ||  // _
            keyCode === 46 ||  // .
            keyCode === 44 ||  // ,
            keyCode === 40 ||  // (
            keyCode === 41 ||  // )
            keyCode === 45 ||  // -
            keyCode === 58 ||  // :
            keyCode === 47 ||  // /
            keyCode === 13 ||  // Enter
            keyCode === 38;    // &


        if (isAlphaNumeric || isAllowedSpecialCharacter) {

            return true;
        }

        alert("Invalid special character.");

        return false;

    });

});


// ======================================================
// 8. Show / Hide Password
// ======================================================

function myFunction() {

    const passwordInput = document.querySelector(
        '#registerForm input[name="Input.Password"]'
    );

    if (!passwordInput) {

        return;
    }

    passwordInput.type =
        passwordInput.type === "password"
            ? "text"
            : "password";
}


// ======================================================
// 9. Show / Hide Confirm Password
// ======================================================

function toggleConfirmPassword() {

    const confirmPasswordInput = document.querySelector(
        '#registerForm input[name="Input.ConfirmPassword"]'
    );

    if (!confirmPasswordInput) {

        return;
    }

    confirmPasswordInput.type =
        confirmPasswordInput.type === "password"
            ? "text"
            : "password";
}


// ======================================================
// 10. Allow Only Alphabets, Numbers and Spaces
// ======================================================

function ValInData(input) {

    if (!input) {

        return;
    }

    input.value = input.value.replace(
        /[^a-zA-Z0-9 ]/g,
        ""
    );
}