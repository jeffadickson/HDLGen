`timescale 1ns/1ps
module hdlgen_mcm_demo_tb;
    reg clk = 0;
    reg rst = 1;
    reg in_valid = 0;
    reg signed [15:0] x = 0;
    wire out_valid;
    wire signed [23:0] y_0;
    wire signed [23:0] y_1;
    wire signed [23:0] y_2;
    wire signed [23:0] y_3;
    wire signed [23:0] y_4;
    wire signed [23:0] y_5;
    always #5 clk = ~clk;
    hdlgen_mcm_demo dut (.clk(clk), .rst(rst), .in_valid(in_valid), .x(x), .out_valid(out_valid)
        , .y_0(y_0)
        , .y_1(y_1)
        , .y_2(y_2)
        , .y_3(y_3)
        , .y_4(y_4)
        , .y_5(y_5)
    );
    integer errors = 0;
    task check_vec;
        input signed [15:0] xv;
        begin
            @(negedge clk);
            in_valid = 1; x = xv;
            @(posedge clk); #1;
            if (!out_valid) begin $display("FAIL: out_valid not asserted"); errors = errors + 1; end
            if ($signed(y_0) !== ($signed(xv) * 5)) begin
                $display("FAIL: x=%0d y_0=%0d expected=%0d", $signed(xv), $signed(y_0), $signed(xv) * 5);
                errors = errors + 1;
            end
            if ($signed(y_1) !== ($signed(xv) * 7)) begin
                $display("FAIL: x=%0d y_1=%0d expected=%0d", $signed(xv), $signed(y_1), $signed(xv) * 7);
                errors = errors + 1;
            end
            if ($signed(y_2) !== ($signed(xv) * 13)) begin
                $display("FAIL: x=%0d y_2=%0d expected=%0d", $signed(xv), $signed(y_2), $signed(xv) * 13);
                errors = errors + 1;
            end
            if ($signed(y_3) !== ($signed(xv) * 29)) begin
                $display("FAIL: x=%0d y_3=%0d expected=%0d", $signed(xv), $signed(y_3), $signed(xv) * 29);
                errors = errors + 1;
            end
            if ($signed(y_4) !== ($signed(xv) * -45)) begin
                $display("FAIL: x=%0d y_4=%0d expected=%0d", $signed(xv), $signed(y_4), $signed(xv) * -45);
                errors = errors + 1;
            end
            if ($signed(y_5) !== ($signed(xv) * 105)) begin
                $display("FAIL: x=%0d y_5=%0d expected=%0d", $signed(xv), $signed(y_5), $signed(xv) * 105);
                errors = errors + 1;
            end
        end
    endtask
    initial begin
        repeat (2) @(posedge clk);
        rst = 0;
        check_vec(0);
        check_vec(1);
        check_vec(-1);
        check_vec(7);
        check_vec(-13);
        check_vec(42);
        check_vec(127);
        check_vec(-256);
        if (errors == 0) $display("PASS: hdlgen_mcm_demo (8 vectors)");
        else begin $display("FAIL: %0d errors", errors); $fatal(1); end
        $finish;
    end
endmodule
