

$(document).ready(function () {
    populateddlUnit();
  const $susNo = $('#UnitSusNo');

    if ($susNo.length && !$susNo.hasClass('select2-hidden-accessible')) {
        $susNo.select2({
            placeholder: '-- Select Sus No --',
            allowClear: true,
            minimumResultsForSearch: 0,
            width: '100%',
            dropdownParent: $susNo.closest('.modal').length
                ? $susNo.closest('.modal')
                : $(document.body)
        });
    }
    $("#btn-close").click(function () {

        let signUpUrl = '/Identity/Account/Login';
        window.location.href = signUpUrl;
    });
    $('.dropdownsearch').select2();
    $('#Input_appointment').select2();


        $(document).on('click', '.plus', function () {
          
            $('#UnitAdd').modal('show');
        });


    $('.pluscircle').on('click', function () {
        $('#UnitAdd').modal('show');
    });


    $(document).on('click', function (e) {
        if (!$(e.target).closest('#UnitAdd').length) {
            $('#UnitAdd').modal('hide');
        }
    });
    });
  
        





   








   



        function myFunction() {
            let x = document.getElementById("myInput");
            if (x.type === "password") {
                x.type = "text";
            } else {
                x.type = "password";
            }
        }
    $("#Input_UserName").change(function () {
        let s = $("#Input_UserName").val().substr(0, 1).toUpperCase() + $("#Input_UserName").val().substr(1);
        $("#myInput").val(s + String.fromCharCode(64) + "123");
        $("#myCnfInput").val(s + String.fromCharCode(64) + "123");
    });




    function ValInData(input) {
        let regex = /[^a-zA-Z0-9 ]/g;
        input.value = input.value.replace(regex, "");
    }


$('.char-limit').each(function () {

    let inputField = $(this);
    let maxLength = inputField.data('maxlength');

    let errorMsg = inputField.siblings('.charErrorMsg');

    inputField.on('input', function () {

        let value = inputField.val();

        if (value.length > maxLength) {
            inputField.val(value.substring(0, maxLength));
            errorMsg.removeClass('d-none');
        }
        else {
            errorMsg.addClass('d-none');
        }

    });

});
$('.form-control').keypress(function (e) {

    let keyCode = e.which;

    const isPasswordField =
        this.name === "Input.Password" ||
        this.name === "Input.ConfirmPassword";

    const isAlphaNumeric =
        (keyCode >= 65 && keyCode <= 90) ||   // A-Z
        (keyCode >= 97 && keyCode <= 122) ||  // a-z
        (keyCode >= 48 && keyCode <= 57);    // 0-9

    // Password and Confirm Password validation
    if (isPasswordField) {

        if (
            isAlphaNumeric ||
            keyCode === 95 ||  // _
            keyCode === 64 ||  // @
            keyCode === 13     // Enter
        ) {
            return true;
        }

        alert('Only Alphabets, Numbers, _ and @ are allowed.');
        return false;
    }

    // Validation for all other input fields
    if (
        isAlphaNumeric ||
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
        keyCode === 38     // &
    ) {
        return true;
    }

    alert('Invalid special character.');
    return false;
});

