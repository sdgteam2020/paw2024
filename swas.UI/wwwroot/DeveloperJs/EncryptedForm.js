$(function () {

    $(document)
        .off("submit.encryptedForm", ".encrypt-form")
        .on("submit.encryptedForm", ".encrypt-form", function (e) {

            e.preventDefault();
          
            const form = this;
            const $form = $(form);

            // Prevent duplicate form submission
            if ($form.data("submitting") === true) {
                return;
            }

            // Validate HTML form
            if (!form.checkValidity()) {
                form.reportValidity();
                return;
            }

            // Validate jQuery unobtrusive validation
            if ($.fn.valid && !$form.valid()) {
                return;
            }

            let encryptedForm = null;

            try {

                // Check encryption function availability
                if (typeof encryptData !== "function") {
                    alert("Encryption service is unavailable.");
                    return;
                }

                // Fetch AntiForgeryToken
                const antiForgeryToken = $form
                    .find('input[name="__RequestVerificationToken"]')
                    .val();

                if (!antiForgeryToken) {
                    alert("Invalid request token.");
                    return;
                }

                // Fetch all enabled form fields
                const formData = $form.serializeArray();

                // Create JSON payload
                const payload = Object.create(null);

                $.each(formData, function (index, field) {

                    // AntiForgeryToken must remain separate
                    if (field.name === "__RequestVerificationToken") {
                        return;
                    }

                    // Password update is not part of user details editing
                    if (field.name === "Password" ||
                        field.name === "ConfirmPassword") {
                        return;
                    }

                    // Reject duplicate field names for these scalar forms
                    if (Object.prototype.hasOwnProperty.call(
                        payload, field.name)) {

                        throw new Error("Duplicate form field.");
                    }

                    // Add form field to payload
                    payload[field.name] = field.value;

                });

                // Check payload
                if (Object.keys(payload).length === 0) {
                    alert("No form data found.");
                    return;
                }

                // Encrypt complete form payload
                const encryptedPayload = encryptData(payload);

                // Validate encrypted response
                if (typeof encryptedPayload !== "string" ||
                    encryptedPayload.trim() === "") {

                    alert("Unable to encrypt form data.");
                    return;
                }

                // Create temporary form for normal POST
                encryptedForm = $("<form>", {

                    method: "POST",
                    action: form.action,
                    style: "display:none;"

                });

                // Add encrypted payload
                encryptedForm.append(

                    $("<input>", {
                        type: "hidden",
                        name: "encrypted_payload",
                        value: encryptedPayload
                    })

                );

                // Add AntiForgeryToken
                encryptedForm.append(

                    $("<input>", {
                        type: "hidden",
                        name: "__RequestVerificationToken",
                        value: antiForgeryToken
                    })

                );

                // Prevent duplicate submission
                $form.data("submitting", true);

                // Disable submit buttons
                $form.find(":submit").prop("disabled", true);

                // Append encrypted form to document
                encryptedForm.appendTo("body");

                // Submit encrypted form without triggering
                // the submit event again
                HTMLFormElement.prototype.submit.call(
                    encryptedForm[0]
                );

            }
            catch (error) {

                // Remove temporary form if submission fails
                if (encryptedForm !== null) {
                    encryptedForm.remove();
                }

                // Allow user to submit again
                $form.removeData("submitting");

                // Enable submit buttons
                $form.find(":submit").prop("disabled", false);

                console.error("Encrypted form submission failed.");

                alert("Unable to submit form. Please try again.");

            }

        });

});